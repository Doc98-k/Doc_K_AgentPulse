using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using AgentPulse.Models;
using Microsoft.AspNetCore.Http.Features;

namespace AgentPulse.Services;

/// <summary>
/// Stateful streaming &lt;think&gt;...&lt;/think&gt; parser with 7-char tail holdback buffer
/// so tags split across SSE chunks never leak into answer text or lose CoT tokens.
/// </summary>
public sealed class ThinkTagStreamSplitter
{
    private enum State { Normal, InThink }
    private State _state = State.Normal;
    private readonly StringBuilder _holdback = new();
    private const string OpenTag = "<think>";
    private const string CloseTag = "</think>";

    public (string AnswerDelta, string ThinkDelta) Feed(string chunk)
    {
        if (string.IsNullOrEmpty(chunk))
            return (string.Empty, string.Empty);

        var ans = new StringBuilder();
        var thk = new StringBuilder();
        _holdback.Append(chunk);

        while (_holdback.Length > 0)
        {
            string buf = _holdback.ToString();
            if (_state == State.Normal)
            {
                int idx = buf.IndexOf(OpenTag, StringComparison.Ordinal);
                if (idx >= 0)
                {
                    if (idx > 0) ans.Append(buf, 0, idx);
                    _holdback.Remove(0, idx + OpenTag.Length);
                    _state = State.InThink;
                    continue;
                }

                // Keep up to OpenTag.Length - 1 = 6 trailing chars if they could start "<think>"
                int keep = TrailingPrefixLength(buf, OpenTag);
                int emit = buf.Length - keep;
                if (emit > 0)
                {
                    ans.Append(buf, 0, emit);
                    _holdback.Remove(0, emit);
                }
                break;
            }
            else
            {
                int idx = buf.IndexOf(CloseTag, StringComparison.Ordinal);
                if (idx >= 0)
                {
                    if (idx > 0) thk.Append(buf, 0, idx);
                    _holdback.Remove(0, idx + CloseTag.Length);
                    _state = State.Normal;
                    continue;
                }

                // Keep up to CloseTag.Length - 1 = 7 trailing chars if they could start "</think>"
                int keep = TrailingPrefixLength(buf, CloseTag);
                int emit = buf.Length - keep;
                if (emit > 0)
                {
                    thk.Append(buf, 0, emit);
                    _holdback.Remove(0, emit);
                }
                break;
            }
        }

        return (ans.ToString(), thk.ToString());
    }

    public (string AnswerDelta, string ThinkDelta) Flush()
    {
        if (_holdback.Length == 0)
            return (string.Empty, string.Empty);
        string rem = _holdback.ToString();
        _holdback.Clear();
        return _state == State.InThink ? (string.Empty, rem) : (rem, string.Empty);
    }

    private static int TrailingPrefixLength(string buf, string tag)
    {
        int max = Math.Min(buf.Length, tag.Length - 1);
        for (int len = max; len >= 1; len--)
        {
            if (buf.AsSpan(buf.Length - len).SequenceEqual(tag.AsSpan(0, len)))
                return len;
        }
        return 0;
    }
}

/// <summary>
/// Opt-in localhost-only SSE tap proxy (127.0.0.1:17421) strictly scoped to Local LLMs
/// (/ollama/*, /lmstudio/*, /llamacpp/*, /vllm/*). Implements all 7 streaming defense rules.
/// </summary>
public sealed class LocalLlmTapProxyService : IAsyncDisposable
{
    private static readonly HashSet<string> HopByHopHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Connection", "Keep-Alive", "Proxy-Authenticate", "Proxy-Authorization",
        "TE", "Trailer", "Transfer-Encoding", "Upgrade", "Content-Length"
    };

    private readonly HttpClient _upstreamHttp;
    private readonly Channel<TurnUsageRecord> _eventQueue;
    private readonly Func<AppSettingsState> _getSettings;
    private readonly Action<TurnUsageRecord> _onTurnObserved;
    private readonly SemaphoreSlim _syncLock = new(1, 1);
    private WebApplication? _app;
    private CancellationTokenSource? _pumpCts;
    private Task? _pumpTask;

    public bool IsRunning => _app is not null;
    public int BoundPort { get; private set; }

    public LocalLlmTapProxyService(Func<AppSettingsState> getSettings, Action<TurnUsageRecord> onTurnObserved)
    {
        _getSettings = getSettings;
        _onTurnObserved = onTurnObserved;
        _eventQueue = Channel.CreateBounded<TurnUsageRecord>(new BoundedChannelOptions(512)
        {
            FullMode = BoundedChannelFullMode.DropOldest,
            SingleReader = true
        });

        var handler = new SocketsHttpHandler
        {
            ConnectTimeout = TimeSpan.FromSeconds(5),
            AutomaticDecompression = DecompressionMethods.None,
            AllowAutoRedirect = false
        };
        _upstreamHttp = new HttpClient(handler)
        {
            Timeout = Timeout.InfiniteTimeSpan
        };
    }

    public async Task SyncStateAsync(bool enabled, int port)
    {
        await _syncLock.WaitAsync();
        try
        {
            if (enabled && _app is not null && BoundPort == port)
                return;

            await StopInternalAsync();
            if (!enabled)
                return;

            WebApplication? app = null;
            try
            {
                var builder = WebApplication.CreateSlimBuilder();
                builder.Logging.ClearProviders();
                builder.WebHost.ConfigureKestrel(k =>
                {
                    k.Limits.MaxRequestBodySize = null;
                    k.Listen(IPAddress.Loopback, port);
                });

                app = builder.Build();
                app.Map("/{runtime}/{**rest}", HandleProxyAsync);

                _pumpCts = new CancellationTokenSource();
                _pumpTask = Task.Run(() => PumpEventsAsync(_pumpCts.Token));
                await app.StartAsync();

                _app = app;
                BoundPort = port;
            }
            catch
            {
                if (app is not null && _app is null)
                {
                    try { await app.DisposeAsync(); } catch { }
                }
                await StopInternalAsync();
            }
        }
        finally
        {
            _syncLock.Release();
        }
    }

    public async Task StopAsync()
    {
        await _syncLock.WaitAsync();
        try
        {
            await StopInternalAsync();
        }
        finally
        {
            _syncLock.Release();
        }
    }

    private async Task StopInternalAsync()
    {
        var app = _app;
        _app = null;
        BoundPort = 0;
        var cts = _pumpCts;
        _pumpCts = null;
        var pump = _pumpTask;
        _pumpTask = null;

        if (cts is not null)
        {
            try { cts.Cancel(); cts.Dispose(); } catch { }
        }
        if (pump is not null)
        {
            try { await pump; } catch { }
        }
        if (app is not null)
        {
            try { await app.StopAsync(); await app.DisposeAsync(); } catch { }
        }
    }

    private async Task PumpEventsAsync(CancellationToken ct)
    {
        try
        {
            await foreach (var turn in _eventQueue.Reader.ReadAllAsync(ct))
            {
                _onTurnObserved(turn);
            }
        }
        catch (OperationCanceledException) { }
    }

    private async Task HandleProxyAsync(HttpContext ctx, string runtime, string? rest)
    {
        // Guard against DNS rebinding and cross-origin browser attacks on local LLMs
        if (ctx.Request.Host.Host is not ("127.0.0.1" or "localhost" or "::1") ||
            (ctx.Request.Headers.Origin is { Count: > 0 } orig && !IsLocalOrigin(orig.ToString())))
        {
            ctx.Response.StatusCode = 403;
            await ctx.Response.WriteAsync("Forbidden: invalid Host or Origin for Local LLM Tap Proxy.");
            return;
        }

        var settings = _getSettings();
        string? upstreamBase = runtime.ToLowerInvariant() switch
        {
            "ollama" => settings.OllamaUrl,
            "lmstudio" => settings.LmStudioUrl,
            "llamacpp" => settings.LlamaCppUrl,
            "vllm" => settings.VllmUrl,
            _ => null
        };

        if (upstreamBase is null || !Uri.TryCreate(upstreamBase, UriKind.Absolute, out var baseUri) || !IsSafeLocalUpstream(baseUri))
        {
            ctx.Response.StatusCode = 403;
            await ctx.Response.WriteAsync("Forbidden upstream: Local LLM Tap Proxy only allows loopback or configured local targets.");
            return;
        }

        var targetUrl = $"{baseUri.ToString().TrimEnd('/')}/{rest ?? ""}{ctx.Request.QueryString}";
        using var reqMsg = new HttpRequestMessage(new HttpMethod(ctx.Request.Method), targetUrl);

        foreach (var h in ctx.Request.Headers)
        {
            if (HopByHopHeaders.Contains(h.Key) || h.Key.Equals("Host", StringComparison.OrdinalIgnoreCase) || h.Key.Equals("Accept-Encoding", StringComparison.OrdinalIgnoreCase))
                continue;
            reqMsg.Headers.TryAddWithoutValidation(h.Key, (IEnumerable<string>)h.Value);
        }

        string? reqModelHint = null;
        if (ctx.Request.ContentLength is > 0 and <= 65536 &&
            ctx.Request.ContentType?.Contains("json", StringComparison.OrdinalIgnoreCase) == true)
        {
            using var ms = new MemoryStream();
            await ctx.Request.Body.CopyToAsync(ms, ctx.RequestAborted);
            var reqBytes = ms.ToArray();
            reqModelHint = TryExtractModel(reqBytes);
            reqMsg.Content = new ByteArrayContent(reqBytes);
            if (!string.IsNullOrEmpty(ctx.Request.ContentType))
                reqMsg.Content.Headers.TryAddWithoutValidation("Content-Type", ctx.Request.ContentType);
        }
        else if (!HttpMethods.IsGet(ctx.Request.Method) && !HttpMethods.IsHead(ctx.Request.Method))
        {
            reqMsg.Content = new StreamContent(ctx.Request.Body);
            if (!string.IsNullOrEmpty(ctx.Request.ContentType))
                reqMsg.Content.Headers.TryAddWithoutValidation("Content-Type", ctx.Request.ContentType);
        }

        var startedAt = DateTimeOffset.UtcNow;
        HttpResponseMessage upstreamResp;
        try
        {
            upstreamResp = await _upstreamHttp.SendAsync(reqMsg, HttpCompletionOption.ResponseHeadersRead, ctx.RequestAborted);
        }
        catch (HttpRequestException ex)
        {
            ctx.Response.StatusCode = 502;
            await ctx.Response.WriteAsync($"Bad Gateway: local runtime unreachable ({ex.Message})");
            return;
        }
        using (upstreamResp)
        {

        ctx.Response.StatusCode = (int)upstreamResp.StatusCode;
        foreach (var h in upstreamResp.Headers)
        {
            if (!HopByHopHeaders.Contains(h.Key))
                ctx.Response.Headers[h.Key] = h.Value.ToArray();
        }
        foreach (var h in upstreamResp.Content.Headers)
        {
            if (!HopByHopHeaders.Contains(h.Key))
                ctx.Response.Headers[h.Key] = h.Value.ToArray();
        }

        ctx.Features.Get<IHttpResponseBodyFeature>()?.DisableBuffering();

        await using var upstreamStream = await upstreamResp.Content.ReadAsStreamAsync(ctx.RequestAborted);
        var buffer = new byte[8192];
        var decoder = Encoding.UTF8.GetDecoder();
        var lineBuffer = new StringBuilder();
        var splitter = new ThinkTagStreamSplitter();
        var thinkingAccum = new StringBuilder();

        string observedModel = reqModelHint ?? runtime;
        long promptTok = 0, cachedTok = 0, outTok = 0;
        bool hasCacheTelemetry = false;
        bool inputIncludesCached = true;

        try
        {
            int read;
            while ((read = await upstreamStream.ReadAsync(buffer.AsMemory(0, buffer.Length), ctx.RequestAborted)) > 0)
            {
                // Rule 3: Forward untouched raw bytes immediately
                await ctx.Response.Body.WriteAsync(buffer.AsMemory(0, read), ctx.RequestAborted);
                await ctx.Response.Body.FlushAsync(ctx.RequestAborted);

                // Rule 3b: Stateful UTF-8 decoder safe across split Hangul chunks
                char[] charBuf = new char[Encoding.UTF8.GetMaxCharCount(read)];
                int charsDecoded = decoder.GetChars(buffer, 0, read, charBuf, 0, flush: false);
                if (charsDecoded > 0)
                {
                    lineBuffer.Append(charBuf, 0, charsDecoded);
                    ProcessLines(lineBuffer, splitter, thinkingAccum, ref observedModel, ref promptTok, ref cachedTok, ref outTok, ref hasCacheTelemetry, ref inputIncludesCached);
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Still emit partial CoT/usage telemetry observed before client cancellation
        }
        finally
        {
            // Flush remaining decoder + line state
            char[] tailChars = new char[8];
            int tailCount = decoder.GetChars(Array.Empty<byte>(), 0, 0, tailChars, 0, flush: true);
            if (tailCount > 0) lineBuffer.Append(tailChars, 0, tailCount);
            if (lineBuffer.Length > 0) lineBuffer.Append('\n');
            ProcessLines(lineBuffer, splitter, thinkingAccum, ref observedModel, ref promptTok, ref cachedTok, ref outTok, ref hasCacheTelemetry, ref inputIncludesCached);
            var (_, tailThink) = splitter.Flush();
            if (!string.IsNullOrEmpty(tailThink)) thinkingAccum.Append(tailThink);

            var finishedAt = DateTimeOffset.UtcNow;
            var cotText = thinkingAccum.ToString();
            if (!string.IsNullOrWhiteSpace(cotText) || promptTok > 0 || outTok > 0)
            {
                var turn = new TurnUsageRecord
                {
                    TurnId = $"proxy-{runtime}-{startedAt.ToUnixTimeMilliseconds()}-{Guid.NewGuid():N}",
                    SessionId = $"proxy-{runtime}-{observedModel}",
                    AgentKind = runtime.ToLowerInvariant(),
                    Model = observedModel,
                    TimestampUtc = finishedAt,
                    TurnStartUtc = startedAt,
                    ThinkingDurationSec = Math.Round((finishedAt - startedAt).TotalSeconds, 2),
                    CoTVisibility = !string.IsNullOrWhiteSpace(cotText) ? CoTVisibility.RawStream : CoTVisibility.Unsupported,
                    CoTText = !string.IsNullOrWhiteSpace(cotText) ? SecretRedactor.TruncateCoT(cotText) : null
                };

                PricingAndCacheEngine.PopulateNormalizedUsage(
                    turn,
                    rawInput: promptTok,
                    rawCacheRead: cachedTok,
                    rawCacheWrite5m: 0,
                    rawCacheWrite1h: 0,
                    rawOutput: outTok,
                    rawReasoning: 0,
                    inputIncludesCached: inputIncludesCached,
                    cacheTelemetryPresent: hasCacheTelemetry);

                _eventQueue.Writer.TryWrite(turn);
            }
        }
        }
    }

    private static void ProcessLines(
        StringBuilder lineBuffer,
        ThinkTagStreamSplitter splitter,
        StringBuilder thinkingAccum,
        ref string model,
        ref long promptTok,
        ref long cachedTok,
        ref long outTok,
        ref bool hasCacheTelemetry,
        ref bool inputIncludesCached)
    {
        string text = lineBuffer.ToString();
        int lastNl = text.LastIndexOf('\n');
        if (lastNl < 0) return;

        string complete = text[..lastNl];
        lineBuffer.Remove(0, lastNl + 1);

        foreach (var raw in complete.Split('\n'))
        {
            var line = raw.Trim();
            if (string.IsNullOrEmpty(line)) continue;
            if (line.StartsWith("data:", StringComparison.OrdinalIgnoreCase))
                line = line[5..].Trim();
            if (line == "[DONE]" || !line.StartsWith('{')) continue;

            try
            {
                using var doc = JsonDocument.Parse(line);
                var root = doc.RootElement;
                if (root.TryGetProperty("model", out var m) && m.GetString() is { Length: > 0 } mn)
                    model = mn;

                // Ollama /api/generate top-level thinking & response (<think> tags)
                if (root.TryGetProperty("thinking", out var topTh) && topTh.GetString() is { Length: > 0 } topThStr)
                    thinkingAccum.Append(topThStr);
                if (root.TryGetProperty("response", out var genResp) && genResp.GetString() is { Length: > 0 } genStr)
                {
                    var (_, thk) = splitter.Feed(genStr);
                    if (!string.IsNullOrEmpty(thk)) thinkingAccum.Append(thk);
                }

                // Ollama /api/chat
                if (root.TryGetProperty("message", out var msg))
                {
                    if (msg.TryGetProperty("thinking", out var th) && th.GetString() is { Length: > 0 } thStr)
                        thinkingAccum.Append(thStr);
                    if (msg.TryGetProperty("content", out var ct) && ct.GetString() is { Length: > 0 } ctStr)
                    {
                        var (_, thk) = splitter.Feed(ctStr);
                        if (!string.IsNullOrEmpty(thk)) thinkingAccum.Append(thk);
                    }
                }

                // OpenAI / llama.cpp / vLLM / LM Studio streaming choices
                if (root.TryGetProperty("choices", out var choices) && choices.ValueKind == JsonValueKind.Array && choices.GetArrayLength() > 0)
                {
                    var c0 = choices[0];
                    if (c0.TryGetProperty("delta", out var delta))
                    {
                        if (delta.TryGetProperty("reasoning_content", out var rc) && rc.GetString() is { Length: > 0 } rcStr)
                            thinkingAccum.Append(rcStr);
                        if (delta.TryGetProperty("reasoning", out var r) && r.GetString() is { Length: > 0 } rStr)
                            thinkingAccum.Append(rStr);
                        if (delta.TryGetProperty("content", out var dc) && dc.GetString() is { Length: > 0 } dcStr)
                        {
                            var (_, thk) = splitter.Feed(dcStr);
                            if (!string.IsNullOrEmpty(thk)) thinkingAccum.Append(thk);
                        }
                    }
                }

                // Ollama native metrics
                if (root.TryGetProperty("prompt_eval_count", out var pec) && pec.TryGetInt64(out var pecVal))
                {
                    promptTok = pecVal;
                    inputIncludesCached = true;
                }
                if (root.TryGetProperty("prompt_eval_cached_count", out var pecc) && pecc.TryGetInt64(out var peccVal))
                {
                    cachedTok = peccVal;
                    hasCacheTelemetry = true;
                }
                if (root.TryGetProperty("eval_count", out var ec) && ec.TryGetInt64(out var ecVal))
                    outTok = ecVal;

                // llama.cpp native timings
                if (root.TryGetProperty("timings", out var timings))
                {
                    if (timings.TryGetProperty("cache_n", out var cn) && cn.TryGetInt64(out var cnVal) &&
                        timings.TryGetProperty("prompt_n", out var pn) && pn.TryGetInt64(out var pnVal))
                    {
                        cachedTok = cnVal;
                        promptTok = pnVal;
                        inputIncludesCached = false;
                        hasCacheTelemetry = true;
                    }
                }

                // OpenAI-compat usage
                if (root.TryGetProperty("usage", out var usage) && usage.ValueKind == JsonValueKind.Object)
                {
                    if (usage.TryGetProperty("prompt_tokens", out var pt) && pt.TryGetInt64(out var ptVal))
                    {
                        promptTok = ptVal;
                        inputIncludesCached = true;
                    }
                    if (usage.TryGetProperty("completion_tokens", out var ct) && ct.TryGetInt64(out var ctVal))
                        outTok = ctVal;
                    if (usage.TryGetProperty("prompt_tokens_details", out var ptd) &&
                        ptd.TryGetProperty("cached_tokens", out var ctok) && ctok.TryGetInt64(out var ctokVal))
                    {
                        cachedTok = ctokVal;
                        hasCacheTelemetry = true;
                    }
                }
            }
            catch { }
        }
    }

    private static string? TryExtractModel(byte[] bytes)
    {
        try
        {
            using var doc = JsonDocument.Parse(bytes);
            if (doc.RootElement.TryGetProperty("model", out var m))
                return m.GetString();
        }
        catch { }
        return null;
    }

    private static bool IsLocalOrigin(string origin) =>
        Uri.TryCreate(origin, UriKind.Absolute, out var uri) && uri.Host is "127.0.0.1" or "localhost" or "::1";

    private static bool IsSafeLocalUpstream(Uri uri)
    {
        if (uri.Scheme is not ("http" or "https")) return false;
        if (uri.IsLoopback) return true;
        if (IPAddress.TryParse(uri.Host, out var ip))
        {
            byte[] b = ip.GetAddressBytes();
            if (b.Length == 4)
            {
                // RFC1918 private LAN (e.g., local LAN GPU rig)
                return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31) || (b[0] == 192 && b[1] == 168);
            }
        }
        return false;
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
        _upstreamHttp.Dispose();
    }
}
