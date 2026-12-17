# Hosting probe

`GET /owner/hosting-probe?key=<Owner:Key>` (task OPS-021) answers, in plain text, the questions about the simply.com
suite that research could not, so the first publish (OPS-022) proves them. The owner opens it once after the first
publish and pastes the output into the OPS-022 pull request; it contains no password.

- The key is compared in constant time (SHA-256 of both values, `CryptographicOperations.FixedTimeEquals`, architecture
  section 4.1). A wrong or missing key, or no configured `Owner:Key`, gives 404.
- `Cache-Control: no-store`, `X-Robots-Tag: noindex`, never output-cached.
- Every check catches its own failure and prints `error: <text>` instead, so a closed database or a blocked outbound
  connection never hides the other lines.

## Lines

| Label | What it shows |
|---|---|
| `Process` | Bitness, architecture, .NET version, runtime identifier and operating system |
| `Hosting model` | `in process` (IIS HTTP server), `out of process` (behind the ASP.NET Core Module) or `not under IIS`, with the server type and process name |
| `Working set` | The process working set in MB |
| `App_Data writable` | Whether a file can be created and deleted in `App_Data/` |
| `MySQL server` | `VERSION()`, `@@local_infile`, `@@max_connections`, `@@max_user_connections`, `@@max_allowed_packet`, `@@time_zone` |
| `Database size` | Data and index size of the site's database from `information_schema.tables` |
| `SELECT 1 round trip median` | Median of 20 `SELECT 1` round trips on one connection |
| `INSERT ... ON DUPLICATE KEY UPDATE` | One multi-row statement of 1,000 rows into a temporary table: success and duration |
| `Outbound HTTPS <address>` | Status code and milliseconds, or the error, for `https://api.github.com/zen` and `https://steamcommunity.com/` |
| `Client address` | `HttpContext.Connection.RemoteIpAddress`, and any `X-Forwarded-For` or `X-Original-For` header (architecture section 3.8) |

## Configuration

The section `HostingProbe` has no fragment file; the defaults are in `HostingProbeOptions.cs` and any of them can be
set in configuration (for example the environment variable `HostingProbe__RoundTripCount`).

| Key | Default |
|---|---|
| `HostingProbe:AppDataDirectory` | `App_Data` (relative to the content root) |
| `HostingProbe:RoundTripCount` | `20` |
| `HostingProbe:InsertRowCount` | `1000` |
| `HostingProbe:OutboundUrls` | `https://api.github.com/zen`, `https://steamcommunity.com/` |
| `HostingProbe:OutboundTimeoutSeconds` | `10` |
| `HostingProbe:OutboundUserAgent` | `VirtualEconomyIndex-HostingProbe` |
