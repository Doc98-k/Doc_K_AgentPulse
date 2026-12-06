using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace AgentPulse.Services;

public sealed class StoredProviderCredential
{
    public string Provider { get; set; } = "";
    public string EncryptedApiKeyBase64 { get; set; } = "";
    public string? ExtraAccountOrTeamId { get; set; }
    public double? ManualBudgetUsd { get; set; }
    public DateTimeOffset UpdatedAtUtc { get; set; }
}

/// <summary>
/// Encrypts optional user API keys using Windows DPAPI (CurrentUser scope) via crypt32.dll.
/// Zero plaintext API keys ever touch disk.
/// </summary>
public sealed class DpapiKeyStore
{
    private readonly string _filePath;
    private readonly object _lock = new();
    private Dictionary<string, StoredProviderCredential> _entries = new(StringComparer.OrdinalIgnoreCase);

    public DpapiKeyStore(string dataDirectory)
    {
        _filePath = Path.Combine(dataDirectory, "keys.dpapi.json");
        Load();
    }

    public IReadOnlyDictionary<string, StoredProviderCredential> GetAllMetadata()
    {
        lock (_lock)
        {
            return new Dictionary<string, StoredProviderCredential>(_entries, StringComparer.OrdinalIgnoreCase);
        }
    }

    public void SetCredential(string provider, string? rawApiKey, string? extraId, double? manualBudgetUsd)
    {
        lock (_lock)
        {
            _entries.TryGetValue(provider, out var existing);
            var entry = existing ?? new StoredProviderCredential { Provider = provider };

            if (!string.IsNullOrWhiteSpace(rawApiKey))
            {
                var plainBytes = Encoding.UTF8.GetBytes(rawApiKey.Trim());
                try
                {
                    var protectedBytes = ProtectBytes(plainBytes);
                    entry.EncryptedApiKeyBase64 = Convert.ToBase64String(protectedBytes);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(plainBytes);
                }
            }

            if (extraId is not null)
                entry.ExtraAccountOrTeamId = string.IsNullOrWhiteSpace(extraId) ? null : extraId.Trim();

            if (manualBudgetUsd.HasValue)
                entry.ManualBudgetUsd = manualBudgetUsd.Value >= 0 ? manualBudgetUsd.Value : null;

            entry.UpdatedAtUtc = DateTimeOffset.UtcNow;
            _entries[provider] = entry;
            Save();
        }
    }

    public void DeleteCredential(string provider)
    {
        lock (_lock)
        {
            if (_entries.Remove(provider))
                Save();
        }
    }

    public string? TryGetDecryptedKey(string provider)
    {
        lock (_lock)
        {
            if (!_entries.TryGetValue(provider, out var entry) || string.IsNullOrWhiteSpace(entry.EncryptedApiKeyBase64))
                return null;

            try
            {
                var protectedBytes = Convert.FromBase64String(entry.EncryptedApiKeyBase64);
                var plainBytes = UnprotectBytes(protectedBytes);
                try
                {
                    return Encoding.UTF8.GetString(plainBytes);
                }
                finally
                {
                    CryptographicOperations.ZeroMemory(plainBytes);
                }
            }
            catch
            {
                return null;
            }
        }
    }

    public string? GetMaskedKey(string provider)
    {
        var key = TryGetDecryptedKey(provider);
        if (string.IsNullOrEmpty(key))
            return null;
        if (key.Length <= 8)
            return "••••" + key[^Math.Min(4, key.Length)..];
        return key[..4] + "••••" + key[^4..];
    }

    private void Load()
    {
        lock (_lock)
        {
            if (!File.Exists(_filePath))
                return;
            try
            {
                var json = File.ReadAllText(_filePath, Encoding.UTF8);
                var loaded = JsonSerializer.Deserialize<Dictionary<string, StoredProviderCredential>>(json);
                if (loaded is not null)
                    _entries = new Dictionary<string, StoredProviderCredential>(loaded, StringComparer.OrdinalIgnoreCase);
            }
            catch
            {
                try { File.Copy(_filePath, _filePath + ".corrupt-" + DateTime.UtcNow.Ticks, overwrite: true); } catch { }
                _entries = new Dictionary<string, StoredProviderCredential>(StringComparer.OrdinalIgnoreCase);
            }
        }
    }

    private void Save()
    {
        var dir = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(dir))
            Directory.CreateDirectory(dir);
        var tmp = _filePath + ".tmp";
        var json = JsonSerializer.Serialize(_entries, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(tmp, json, Encoding.UTF8);
        File.Move(tmp, _filePath, overwrite: true);
    }

    // Win32 DPAPI P/Invoke (zero NuGet packages required)
    private const int CRYPTPROTECT_UI_FORBIDDEN = 0x1;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DATA_BLOB
    {
        public int cbData;
        public IntPtr pbData;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(
        ref DATA_BLOB pDataIn,
        string? szDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        out DATA_BLOB pDataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(
        ref DATA_BLOB pDataIn,
        IntPtr ppszDataDescr,
        IntPtr pOptionalEntropy,
        IntPtr pvReserved,
        IntPtr pPromptStruct,
        int dwFlags,
        out DATA_BLOB pDataOut);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr LocalFree(IntPtr hMem);

    public static byte[] ProtectBytes(byte[] plain)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("DPAPI requires Windows.");

        var inHandle = GCHandle.Alloc(plain, GCHandleType.Pinned);
        DATA_BLOB outBlob = default;
        try
        {
            var inBlob = new DATA_BLOB { cbData = plain.Length, pbData = inHandle.AddrOfPinnedObject() };
            if (!CryptProtectData(ref inBlob, "AgentPulse", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, out outBlob))
                throw new InvalidOperationException($"CryptProtectData failed: {Marshal.GetLastWin32Error()}");

            var output = new byte[outBlob.cbData];
            Marshal.Copy(outBlob.pbData, output, 0, outBlob.cbData);
            return output;
        }
        finally
        {
            if (inHandle.IsAllocated) inHandle.Free();
            if (outBlob.pbData != IntPtr.Zero) LocalFree(outBlob.pbData);
        }
    }

    public static byte[] UnprotectBytes(byte[] cipher)
    {
        if (!OperatingSystem.IsWindows())
            throw new PlatformNotSupportedException("DPAPI requires Windows.");

        var inHandle = GCHandle.Alloc(cipher, GCHandleType.Pinned);
        DATA_BLOB outBlob = default;
        try
        {
            var inBlob = new DATA_BLOB { cbData = cipher.Length, pbData = inHandle.AddrOfPinnedObject() };
            if (!CryptUnprotectData(ref inBlob, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CRYPTPROTECT_UI_FORBIDDEN, out outBlob))
                throw new InvalidOperationException($"CryptUnprotectData failed: {Marshal.GetLastWin32Error()}");

            var output = new byte[outBlob.cbData];
            Marshal.Copy(outBlob.pbData, output, 0, outBlob.cbData);
            return output;
        }
        finally
        {
            if (inHandle.IsAllocated) inHandle.Free();
            if (outBlob.pbData != IntPtr.Zero) LocalFree(outBlob.pbData);
        }
    }
}
