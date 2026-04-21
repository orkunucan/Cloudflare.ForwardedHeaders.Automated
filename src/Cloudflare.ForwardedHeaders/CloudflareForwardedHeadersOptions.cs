using System;

namespace Cloudflare.ForwardedHeaders;

/// <summary>
/// Options for fetching Cloudflare IP ranges and optional background refresh.
/// </summary>
public sealed class CloudflareForwardedHeadersOptions
{
    /// <summary>
    /// Maximum time to wait for each HTTP request when downloading Cloudflare IP lists.
    /// </summary>
    public TimeSpan FetchTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// When set to a positive interval, registered <see cref="Microsoft.Extensions.Hosting.IHostedService"/>
    /// periodically refreshes <see cref="Microsoft.AspNetCore.Builder.ForwardedHeadersOptions.KnownNetworks"/>.
    /// When <see langword="null"/> or non-positive, no background refresh runs.
    /// </summary>
    public TimeSpan? RefreshInterval { get; set; }
}
