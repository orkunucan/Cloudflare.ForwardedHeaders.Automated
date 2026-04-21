using System;

namespace Cloudflare.ForwardedHeaders;

/// <summary>
/// Default names and endpoints used by the Cloudflare forwarded headers integration.
/// </summary>
public static class CloudflareForwardedHeadersDefaults
{
    /// <summary>
    /// Named <see cref="System.Net.Http.HttpClient"/> registration used to download Cloudflare IP ranges.
    /// </summary>
    public const string HttpClientName = "Cloudflare.ForwardedHeaders";

    /// <summary>
    /// Official Cloudflare IPv4 CIDR list endpoint.
    /// </summary>
    public static readonly Uri Ipv4Endpoint = new Uri("https://www.cloudflare.com/ips-v4", UriKind.Absolute);

    /// <summary>
    /// Official Cloudflare IPv6 CIDR list endpoint.
    /// </summary>
    public static readonly Uri Ipv6Endpoint = new Uri("https://www.cloudflare.com/ips-v6", UriKind.Absolute);
}
