using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using AgentPulse.Models;

namespace AgentPulse.Services;

/// <summary>
/// Vendor-agnostic Windows hardware telemetry using native Win32 P/Invoke:
/// - PdhAddEnglishCounterW for GPU Dedicated VRAM, Shared RAM Spill, and Engine Utilization (works on Korean Windows!)
/// - GetExtendedTcpTable for port-to-PID mapping without spawning netstat
/// - CreateToolhelp32Snapshot for process-tree RAM aggregation
/// - Optional non-blocking nvidia-smi adapter summary (cached every 4s)
/// </summary>
public sealed class WindowsHardwareMonitorService : IDisposable
{
    private readonly object _sampleLock = new();
    private IntPtr _pdhQuery = IntPtr.Zero;
    private IntPtr _pdhDedicated = IntPtr.Zero;
    private IntPtr _pdhShared = IntPtr.Zero;
    private IntPtr _pdhEngine = IntPtr.Zero;
    private bool _pdhInitialized;
    private bool _hasEngineBaseline;

    private DateTimeOffset _lastNvidiaCheck = DateTimeOffset.MinValue;
    private List<GpuAdapterSummary> _cachedNvidiaGpus = new();

    private static (string Pattern, string DisplayName, string Category, bool ExactMatch)[] KnownTargets =>
    [
        ("ollama", "Ollama", "LocalLLM", false),
        ("lm studio", "LM Studio", "LocalLLM", false),
        ("lms", "LM Studio CLI", "LocalLLM", true),
        ("llama-server", "llama.cpp Server", "LocalLLM", false),
        ("koboldcpp", "KoboldCpp", "LocalLLM", false),
        ("jan", "Jan AI", "LocalLLM", true),
        ("gpt4all", "GPT4All", "LocalLLM", false),
        ("anythingllm", "AnythingLLM", "LocalLLM", false),
        ("cherry studio", "Cherry Studio", "LocalLLM", false),
        ("tabby", "TabbyML", "LocalLLM", true),
        ("claude", "Claude Code", "Agent", false),
        ("codex", "Codex", "Agent", false),
        ("grok", "Grok", "Agent", true),
        ("aider", "Aider", "Agent", true),
        ("opencode", "OpenCode", "Agent", true),
        ("goose", "Goose", "Agent", true),
        ("cline", "Cline", "Agent", true),
        ("antigravity", "Antigravity", "Workspace", false),
        ("language_server_windows", "Antigravity Runtime", "Workspace", false),
        ("cursor", "Cursor", "Editor", true),
        ("windsurf", "Windsurf", "Editor", true),
        ("zed", "Zed", "Editor", true),
        ("code", "VS Code", "Editor", true),
        ("rider", "JetBrains Rider", "Editor", true),
        ("pycharm", "PyCharm", "Editor", false),
        ("idea64", "IntelliJ IDEA", "Editor", true),
        ("gemini", "Gemini", "Agent", false),
        ("vllm", "vLLM", "LocalLLM", true)
    ];

    public WindowsHardwareMonitorService()
    {
        TryInitPdh();
    }

    public (double UsedMb, double TotalMb) SampleSystemMemory()
    {
        if (!OperatingSystem.IsWindows()) return (0, 0);
        try
        {
            var mem = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
            if (!GlobalMemoryStatusEx(ref mem))
                return (0, 0);
            double totalMb = mem.ullTotalPhys / (1024.0 * 1024.0);
            double availMb = mem.ullAvailPhys / (1024.0 * 1024.0);
            double usedMb = Math.Max(0, totalMb - availMb);
            return (Math.Round(usedMb, 0), Math.Round(totalMb, 0));
        }
        catch
        {
            return (0, 0);
        }
    }

    public SystemHardwareSummary BuildSystemHardwareSummary(List<GpuAdapterSummary> gpus)
    {
        var (ramUsedMb, ramTotalMb) = SampleSystemMemory();
        double vramUsedMb = gpus.Sum(g => g.UsedVramMb);
        double vramTotalMb = gpus.Sum(g => g.TotalVramMb);
        string src = gpus.FirstOrDefault()?.Source ?? "";
        return new SystemHardwareSummary
        {
            RamUsedMb = ramUsedMb,
            RamTotalMb = ramTotalMb,
            VramUsedMb = Math.Round(vramUsedMb, 1),
            VramTotalMb = Math.Round(vramTotalMb, 1),
            VramSource = src
        };
    }

    public (List<LocalProcessMemoryInfo> Processes, List<GpuAdapterSummary> Gpus) Sample()
    {
        lock (_sampleLock)
        {
            var portByPid = GetListeningPortsByPid();
            var (vramDedByPid, vramSharedByPid, gpuUtilByPid) = SamplePdhGpuMetrics();
            var processes = CollectTargetProcesses(portByPid, vramDedByPid, vramSharedByPid, gpuUtilByPid);
            var gpus = GetGpuSummaries(vramDedByPid, gpuUtilByPid);
            return (processes, gpus);
        }
    }

    private List<LocalProcessMemoryInfo> CollectTargetProcesses(
        Dictionary<int, List<int>> portByPid,
        Dictionary<int, double> vramDedByPid,
        Dictionary<int, double> vramSharedByPid,
        Dictionary<int, double> gpuUtilByPid)
    {
        var result = new List<LocalProcessMemoryInfo>();
        var parentMap = GetParentProcessMap();
        var allProcs = Process.GetProcesses();
        var byPid = new Dictionary<int, Process>();

        foreach (var p in allProcs)
        {
            byPid[p.Id] = p;
        }

        try
        {
            // Build child lookup
            var childrenOf = new Dictionary<int, List<int>>();
            foreach (var (pid, ppid) in parentMap)
            {
                if (!childrenOf.TryGetValue(ppid, out var list))
                {
                    list = new List<int>();
                    childrenOf[ppid] = list;
                }
                list.Add(pid);
            }

            var visitedRoots = new HashSet<int>();
            foreach (var proc in allProcs)
            {
                string procName;
                try { procName = proc.ProcessName; }
                catch { continue; }

                var match = MatchTarget(procName);
                if (match is null)
                    continue;

                // If parent is also a matched target of same group, aggregate under root
                if (parentMap.TryGetValue(proc.Id, out var ppid) && byPid.TryGetValue(ppid, out var parentProc))
                {
                    try
                    {
                        if (MatchTarget(parentProc.ProcessName) is not null)
                            continue;
                    }
                    catch { }
                }

                if (!visitedRoots.Add(proc.Id))
                    continue;

                var treePids = new List<int>();
                var queue = new Queue<int>();
                queue.Enqueue(proc.Id);
                var seenInTree = new HashSet<int> { proc.Id };

                while (queue.Count > 0)
                {
                    int cur = queue.Dequeue();
                    treePids.Add(cur);
                    if (childrenOf.TryGetValue(cur, out var kids))
                    {
                        foreach (var kid in kids)
                        {
                            if (seenInTree.Add(kid))
                                queue.Enqueue(kid);
                        }
                    }
                }

                double privMb = 0, wsMb = 0, dedMb = 0, sharedMb = 0, gpuPct = 0;
                var ports = new HashSet<int>();

                foreach (var pid in treePids)
                {
                    if (byPid.TryGetValue(pid, out var pObj))
                    {
                        try
                        {
                            privMb += pObj.PrivateMemorySize64 / (1024.0 * 1024.0);
                            wsMb += pObj.WorkingSet64 / (1024.0 * 1024.0);
                        }
                        catch { }
                    }

                    if (vramDedByPid.TryGetValue(pid, out var d)) dedMb += d;
                    if (vramSharedByPid.TryGetValue(pid, out var s)) sharedMb += s;
                    if (gpuUtilByPid.TryGetValue(pid, out var g)) gpuPct = Math.Max(gpuPct, g);
                    if (portByPid.TryGetValue(pid, out var pList))
                    {
                        foreach (var pt in pList) ports.Add(pt);
                    }
                }

                result.Add(new LocalProcessMemoryInfo
                {
                    Pid = proc.Id,
                    Name = $"{match.Value.DisplayName} ({procName})",
                    Category = match.Value.Category,
                    ChildProcessCount = Math.Max(0, treePids.Count - 1),
                    RamPrivateMb = Math.Round(privMb, 1),
                    RamWorkingSetMb = Math.Round(wsMb, 1),
                    DedicatedVramMb = Math.Round(dedMb, 1),
                    SharedGpuMemoryMb = Math.Round(sharedMb, 1),
                    GpuUtilizationPercent = Math.Round(Math.Min(100.0, gpuPct), 1),
                    ListeningPorts = ports.OrderBy(x => x).ToList()
                });
            }
        }
        finally
        {
            foreach (var p in allProcs)
            {
                try { p.Dispose(); } catch { }
            }
        }

        return result
            .OrderByDescending(p => p.DedicatedVramMb + p.RamWorkingSetMb)
            .ToList();
    }

    private static (string Pattern, string DisplayName, string Category, bool ExactMatch)? MatchTarget(string processName)
    {
        var lower = processName.ToLowerInvariant();
        foreach (var t in KnownTargets)
        {
            if (t.ExactMatch ? lower == t.Pattern : lower.Contains(t.Pattern, StringComparison.Ordinal))
                return t;
        }
        return null;
    }

    private List<GpuAdapterSummary> GetGpuSummaries(Dictionary<int, double> vramDedByPid, Dictionary<int, double> gpuUtilByPid)
    {
        if ((DateTimeOffset.UtcNow - _lastNvidiaCheck).TotalSeconds >= 4)
        {
            _lastNvidiaCheck = DateTimeOffset.UtcNow;
            var probed = TryQueryNvidiaSmi();
            if (probed.Count > 0)
                _cachedNvidiaGpus = probed;
        }

        if (_cachedNvidiaGpus.Count > 0)
            return _cachedNvidiaGpus;

        double totalDed = vramDedByPid.Values.Sum();
        double maxUtil = gpuUtilByPid.Values.DefaultIfEmpty(0).Max();
        if (totalDed > 0 || maxUtil > 0)
        {
            return new List<GpuAdapterSummary>
            {
                new()
                {
                    Name = "Windows WDDM GPU (PDH)",
                    TotalVramMb = 0,
                    UsedVramMb = Math.Round(totalDed, 1),
                    UtilizationPercent = Math.Round(maxUtil, 1),
                    Source = "pdh"
                }
            };
        }

        return new List<GpuAdapterSummary>();
    }

    private static List<GpuAdapterSummary> TryQueryNvidiaSmi()
    {
        var list = new List<GpuAdapterSummary>();
        try
        {
            using var proc = new Process();
            proc.StartInfo = new ProcessStartInfo
            {
                FileName = "nvidia-smi",
                Arguments = "--query-gpu=name,memory.total,memory.used,temperature.gpu,power.draw,utilization.gpu --format=csv,noheader,nounits",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            if (!proc.Start()) return list;
            var outTask = proc.StandardOutput.ReadToEndAsync();
            var errTask = proc.StandardError.ReadToEndAsync();
            if (!proc.WaitForExit(1500))
            {
                try { proc.Kill(); } catch { }
                return list;
            }
            if (proc.ExitCode != 0) return list;

            var output = outTask.GetAwaiter().GetResult();
            _ = errTask.GetAwaiter().GetResult();
            foreach (var rawLine in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var cols = rawLine.Split(',').Select(c => c.Trim()).ToArray();
                if (cols.Length < 6) continue;
                double.TryParse(cols[1], System.Globalization.CultureInfo.InvariantCulture, out var tot);
                double.TryParse(cols[2], System.Globalization.CultureInfo.InvariantCulture, out var used);
                double.TryParse(cols[3], System.Globalization.CultureInfo.InvariantCulture, out var temp);
                double.TryParse(cols[4], System.Globalization.CultureInfo.InvariantCulture, out var watts);
                double.TryParse(cols[5], System.Globalization.CultureInfo.InvariantCulture, out var util);

                list.Add(new GpuAdapterSummary
                {
                    Name = cols[0],
                    TotalVramMb = tot,
                    UsedVramMb = used,
                    TemperatureC = temp > 0 ? temp : null,
                    PowerWatts = watts > 0 ? watts : null,
                    UtilizationPercent = util,
                    Source = "nvidia-smi"
                });
            }
        }
        catch { }
        return list;
    }

    #region PDH (PdhAddEnglishCounterW — Korean & Multilingual Windows Safe)

    private void TryInitPdh()
    {
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            if (PdhOpenQueryW(null, IntPtr.Zero, out _pdhQuery) != 0)
                return;

            // MUST use PdhAddEnglishCounterW so Korean Windows doesn't fail with 0xC0000BB8
            PdhAddEnglishCounterW(_pdhQuery, @"\GPU Process Memory(*)\Dedicated Usage", IntPtr.Zero, out _pdhDedicated);
            PdhAddEnglishCounterW(_pdhQuery, @"\GPU Process Memory(*)\Shared Usage", IntPtr.Zero, out _pdhShared);
            PdhAddEnglishCounterW(_pdhQuery, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out _pdhEngine);

            PdhCollectQueryData(_pdhQuery);
            _pdhInitialized = true;
        }
        catch
        {
            _pdhInitialized = false;
        }
    }

    private (Dictionary<int, double> DedicatedMb, Dictionary<int, double> SharedMb, Dictionary<int, double> UtilPct) SamplePdhGpuMetrics()
    {
        var ded = new Dictionary<int, double>();
        var shared = new Dictionary<int, double>();
        var util = new Dictionary<int, double>();

        if (!_pdhInitialized || _pdhQuery == IntPtr.Zero)
            return (ded, shared, util);

        try
        {
            if (PdhCollectQueryData(_pdhQuery) != 0)
                return (ded, shared, util);

            if (_pdhDedicated != IntPtr.Zero)
            {
                foreach (var (name, val) in ReadFormattedArray(_pdhDedicated))
                {
                    if (TryParsePid(name, out var pid))
                        ded[pid] = ded.GetValueOrDefault(pid) + (val / (1024.0 * 1024.0));
                }
            }

            if (_pdhShared != IntPtr.Zero)
            {
                foreach (var (name, val) in ReadFormattedArray(_pdhShared))
                {
                    if (TryParsePid(name, out var pid))
                        shared[pid] = shared.GetValueOrDefault(pid) + (val / (1024.0 * 1024.0));
                }
            }

            if (_pdhEngine != IntPtr.Zero && _hasEngineBaseline)
            {
                foreach (var (name, val) in ReadFormattedArray(_pdhEngine))
                {
                    if (TryParsePid(name, out var pid))
                        util[pid] = Math.Max(util.GetValueOrDefault(pid), val);
                }
            }
            _hasEngineBaseline = true;
        }
        catch { }

        return (ded, shared, util);
    }

    private static bool TryParsePid(string instanceName, out int pid)
    {
        pid = 0;
        var m = Regex.Match(instanceName, @"^pid_(\d+)_");
        return m.Success && int.TryParse(m.Groups[1].Value, out pid);
    }

    private static List<(string Name, double Value)> ReadFormattedArray(IntPtr counter)
    {
        var items = new List<(string, double)>();
        uint bufferSize = 0;
        uint itemCount = 0;
        uint status = PdhGetFormattedCounterArrayW(counter, PDH_FMT_DOUBLE, ref bufferSize, ref itemCount, IntPtr.Zero);
        if (status != PDH_MORE_DATA || bufferSize == 0)
            return items;

        IntPtr buffer = Marshal.AllocHGlobal((int)bufferSize);
        try
        {
            status = PdhGetFormattedCounterArrayW(counter, PDH_FMT_DOUBLE, ref bufferSize, ref itemCount, buffer);
            if (status != 0) return items;

            int structSize = Marshal.SizeOf<PDH_FMT_COUNTERVALUE_ITEM>();
            for (int i = 0; i < itemCount; i++)
            {
                var item = Marshal.PtrToStructure<PDH_FMT_COUNTERVALUE_ITEM>(buffer + i * structSize);
                // Accept both PDH_CSTATUS_VALID_DATA (0) and PDH_CSTATUS_NEW_DATA (1)
                if ((item.FmtValue.CStatus == 0 || item.FmtValue.CStatus == 1) && item.szName != IntPtr.Zero)
                {
                    var name = Marshal.PtrToStringUni(item.szName) ?? "";
                    items.Add((name, item.FmtValue.doubleValue));
                }
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
        return items;
    }

    private const uint PDH_FMT_DOUBLE = 0x00000200;
    private const uint PDH_MORE_DATA = 0x800007D2;

    [StructLayout(LayoutKind.Sequential)]
    private struct PDH_FMT_COUNTERVALUE
    {
        public uint CStatus;
        public double doubleValue;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PDH_FMT_COUNTERVALUE_ITEM
    {
        public IntPtr szName;
        public PDH_FMT_COUNTERVALUE FmtValue;
    }

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhOpenQueryW(string? szDataSource, IntPtr dwUserData, out IntPtr phQuery);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhAddEnglishCounterW(IntPtr hQuery, string szFullCounterPath, IntPtr dwUserData, out IntPtr phCounter);

    [DllImport("pdh.dll")]
    private static extern uint PdhCollectQueryData(IntPtr hQuery);

    [DllImport("pdh.dll", CharSet = CharSet.Unicode)]
    private static extern uint PdhGetFormattedCounterArrayW(IntPtr hCounter, uint dwFormat, ref uint lpdwBufferSize, ref uint lpdwItemCount, IntPtr ItemBuffer);

    [DllImport("pdh.dll")]
    private static extern uint PdhCloseQuery(IntPtr hQuery);

    #endregion

    #region GetExtendedTcpTable & CreateToolhelp32Snapshot

    private static Dictionary<int, List<int>> GetListeningPortsByPid()
    {
        var map = new Dictionary<int, List<int>>();
        if (!OperatingSystem.IsWindows()) return map;

        ReadTcpTable(AF_INET, map);
        ReadTcpTable(AF_INET6, map);
        return map;
    }

    private static void ReadTcpTable(int af, Dictionary<int, List<int>> map)
    {
        const int ErrorInsufficientBuffer = 122;
        int size = 0;
        int rc = GetExtendedTcpTable(IntPtr.Zero, ref size, false, af, TCP_TABLE_OWNER_PID_LISTENER, 0);
        if (size <= 0) return;

        IntPtr buf = Marshal.AllocHGlobal(size);
        try
        {
            for (int attempt = 0; attempt < 4; attempt++)
            {
                rc = GetExtendedTcpTable(buf, ref size, false, af, TCP_TABLE_OWNER_PID_LISTENER, 0);
                if (rc == 0) break;
                if (rc != ErrorInsufficientBuffer || size <= 0) return;
                Marshal.FreeHGlobal(buf);
                buf = Marshal.AllocHGlobal(size);
            }
            if (rc != 0) return;

            int numEntries = Marshal.ReadInt32(buf);
            IntPtr rowPtr = buf + 4;
            int rowSize = af == AF_INET ? Marshal.SizeOf<MIB_TCPROW_OWNER_PID>() : Marshal.SizeOf<MIB_TCP6ROW_OWNER_PID>();

            for (int i = 0; i < numEntries; i++)
            {
                int port;
                int pid;
                if (af == AF_INET)
                {
                    var row = Marshal.PtrToStructure<MIB_TCPROW_OWNER_PID>(rowPtr);
                    port = IPAddress.NetworkToHostOrder((short)(row.localPort & 0xFFFF)) & 0xFFFF;
                    pid = (int)row.owningPid;
                }
                else
                {
                    var row = Marshal.PtrToStructure<MIB_TCP6ROW_OWNER_PID>(rowPtr);
                    port = IPAddress.NetworkToHostOrder((short)(row.localPort & 0xFFFF)) & 0xFFFF;
                    pid = (int)row.owningPid;
                }

                if (!map.TryGetValue(pid, out var list))
                {
                    list = new List<int>();
                    map[pid] = list;
                }
                if (!list.Contains(port)) list.Add(port);

                rowPtr += rowSize;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buf);
        }
    }

    private static Dictionary<int, int> GetParentProcessMap()
    {
        var map = new Dictionary<int, int>();
        if (!OperatingSystem.IsWindows()) return map;

        IntPtr snap = CreateToolhelp32Snapshot(TH32CS_SNAPPROCESS, 0);
        if (snap == new IntPtr(-1)) return map;
        try
        {
            var entry = new PROCESSENTRY32 { dwSize = (uint)Marshal.SizeOf<PROCESSENTRY32>() };
            if (Process32FirstW(snap, ref entry))
            {
                do
                {
                    map[(int)entry.th32ProcessID] = (int)entry.th32ParentProcessID;
                } while (Process32NextW(snap, ref entry));
            }
        }
        finally
        {
            CloseHandle(snap);
        }
        return map;
    }

    private const int AF_INET = 2;
    private const int AF_INET6 = 23;
    private const int TCP_TABLE_OWNER_PID_LISTENER = 3;
    private const uint TH32CS_SNAPPROCESS = 0x00000002;

    [StructLayout(LayoutKind.Sequential)]
    private struct MIB_TCPROW_OWNER_PID
    {
        public uint state;
        public uint localAddr;
        public uint localPort;
        public uint remoteAddr;
        public uint remotePort;
        public uint owningPid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MIB_TCP6ROW_OWNER_PID
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] localAddr;
        public uint localScopeId;
        public uint localPort;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 16)]
        public byte[] remoteAddr;
        public uint remoteScopeId;
        public uint remotePort;
        public uint state;
        public uint owningPid;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct PROCESSENTRY32
    {
        public uint dwSize;
        public uint cntUsage;
        public uint th32ProcessID;
        public IntPtr th32DefaultHeapID;
        public uint th32ModuleID;
        public uint cntThreads;
        public uint th32ParentProcessID;
        public int pcPriClassBase;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string szExeFile;
    }

    [DllImport("iphlpapi.dll")]
    private static extern int GetExtendedTcpTable(IntPtr pTcpTable, ref int pdwSize, bool bOrder, int ulAf, int TableClass, uint Reserved);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateToolhelp32Snapshot(uint dwFlags, uint th32ProcessID);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool Process32FirstW(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool Process32NextW(IntPtr hSnapshot, ref PROCESSENTRY32 lppe);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr hObject);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
    private struct MEMORYSTATUSEX
    {
        public uint dwLength;
        public uint dwMemoryLoad;
        public ulong ullTotalPhys;
        public ulong ullAvailPhys;
        public ulong ullTotalPageFile;
        public ulong ullAvailPageFile;
        public ulong ullTotalVirtual;
        public ulong ullAvailVirtual;
        public ulong ullAvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Auto, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MEMORYSTATUSEX lpBuffer);

    #endregion

    public void Dispose()
    {
        lock (_sampleLock)
        {
            _pdhInitialized = false;
            if (_pdhQuery != IntPtr.Zero)
            {
                try { PdhCloseQuery(_pdhQuery); } catch { }
                _pdhQuery = IntPtr.Zero;
            }
        }
    }
}
