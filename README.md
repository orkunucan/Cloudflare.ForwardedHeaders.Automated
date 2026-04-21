# Cloudflare.ForwardedHeaders

**Repository:** [github.com/orkunucan/Cloudflare.ForwardedHeaders.Automated](https://github.com/orkunucan/Cloudflare.ForwardedHeaders.Automated)

NuGet package for ASP.NET Core that downloads [Cloudflare IP ranges](https://www.cloudflare.com/ips/) (IPv4 and IPv6) and applies them to `ForwardedHeadersOptions.KnownNetworks`, so `UseForwardedHeaders()` trusts Cloudflare edge addresses when processing `X-Forwarded-*` headers.

- **Target:** `netstandard2.0` (ASP.NET Core 2.2+ and modern .NET).
- **Startup:** Fetches `https://www.cloudflare.com/ips-v4` and `https://www.cloudflare.com/ips-v6` with a configurable timeout.
- **Fallback:** If the network is unavailable, an embedded snapshot of CIDR lines is used.
- **Optional refresh:** `RefreshInterval` enables a background service that periodically refreshes `KnownNetworks`.

## Installation

```bash
dotnet add package Cloudflare.ForwardedHeaders
```

## Usage

In `Program.cs` or `Startup.ConfigureServices`:

```csharp
using Cloudflare.ForwardedHeaders;

services.AddCloudflareForwardedHeaders(options =>
{
    options.FetchTimeout = TimeSpan.FromSeconds(10);
    options.RefreshInterval = TimeSpan.FromHours(24); // omit or null to disable background refresh
});
```

In the HTTP pipeline (before other middleware that depends on `HttpContext.Connection` or scheme):

```csharp
app.UseForwardedHeaders();
```

The package registers `ForwardedHeadersOptions` (required for `UseForwardedHeaders()`), sets `ForwardedHeaders` to `X-Forwarded-For` and `X-Forwarded-Proto` by default, and populates `KnownNetworks` from Cloudflare CIDRs.

## Notes

- **Microsoft.AspNetCore.HttpOverrides 2.x** does not provide `IServiceCollection.AddForwardedHeaders()`. This library registers `ForwardedHeadersOptions` via `services.Configure<ForwardedHeadersOptions>(...)`, which is sufficient for `UseForwardedHeaders()`.
- **Thread safety:** Updates to `KnownNetworks` use a shared lock so startup configuration and the optional background refresher do not race with request handling.

## Building the package

```bash
dotnet pack src/Cloudflare.ForwardedHeaders/Cloudflare.ForwardedHeaders.csproj -c Release
```

## License

MIT
