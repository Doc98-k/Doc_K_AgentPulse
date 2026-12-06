# Security Policy

## Local-Only Design Guarantees

AgentPulse is engineered from the ground up as a local desktop telemetry monitor for Windows 10/11:

- **Loopback-Only Binding**: The embedded Kestrel dashboard server binds strictly to `127.0.0.1` (ports `17420–17429`, writing the bound port to `active-port.txt`). An optional local LLM tap proxy, when explicitly enabled in settings, also binds strictly to loopback (`127.0.0.1:17421` by default; note if `17420` is occupied and the dashboard binds `17421`, starting the tap proxy fails closed rather than binding non-loopback). There is no public LAN exposure or unauthenticated remote listener.
- **Session Authentication**: `/api/*` endpoints and the SSE `/api/stream` endpoint validate `Origin` and `Host` headers and require either an `ap_session` HttpOnly SameSite=Strict cookie, a loopback `?token=` query parameter, or a loopback `Authorization: Bearer <token>` header verified with constant-time comparison (`CryptographicOperations.FixedTimeEquals`). The only two unauthenticated `/api/*` routes are:
  - `/api/health` (loopback status/version probe), and
  - `/api/hooks/claude` (loopback non-browser CLI statusLine ingest guarded against cross-origin browser requests).
- **Encrypted Credential Storage**: API keys entered in the **API Balances · Hooks** tab are encrypted at rest using Windows DPAPI (`ProtectedData` scoped to `DataProtectionScope.CurrentUser`) and are never logged or exported in plaintext.
- **Zero Unsolicited Telemetry**: AgentPulse sends zero analytics, crash reports, or usage telemetry to external servers. Outbound network calls occur *only* for:
  - Official provider billing/balance APIs when a user explicitly saves an API key (`openrouter.ai`, `api.anthropic.com`, `api.openai.com`, `api.deepseek.com`, `api.moonshot.ai` / `api.moonshot.cn`, `api.siliconflow.com` / `api.siliconflow.cn`, `management-api.x.ai`),
  - Local inference server probes (`127.0.0.1:11434`, `:1234`, `:8080`, `:8000`, `OLLAMA_HOST`, or user-configured endpoint URLs in `settings.json`), and
  - Optional tap proxy forwarding strictly to loopback or RFC-1918 private LAN addresses (`10.x`, `172.16–31.x`, `192.168.x`) only when explicitly enabled by the user.
- **Privacy Mask & Secret Redaction**: `Mask ON` scrubs local OS usernames from displayed filesystem paths, replaces machine hostname with `Local PC` (while keeping trailing project folder names readable), and redacts token/key strings matching provider prefixes automatically.
- **Non-Destructive Hook Installation**: Enabling the optional Claude Code `statusLine` integration preserves and chains any pre-existing user `statusLine` command in `~/.claude/settings.json`.

## Supported Versions

| Version | Supported |
| ------- | --------- |
| 1.1.x   | Yes       |
| < 1.1.0 | No (upgrade recommended) |

## Reporting a Vulnerability

If you discover a security issue (such as credential leakage, loopback bypass, path traversal, or XSS in the WebView2 UI), please do **not** open a public issue with exploit details first. Instead:

1. Use GitHub's **Private Vulnerability Reporting** ("Security" tab -> "Report a vulnerability") if enabled on the repository, or
2. Open a minimal issue asking to establish a private security channel before sharing reproduction payloads.

Please avoid including personal workspace paths, real API keys, or local session transcripts in reports.
