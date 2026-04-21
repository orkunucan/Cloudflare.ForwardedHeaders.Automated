using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cloudflare.ForwardedHeaders.Internal;

internal sealed class CloudflareIpRangeFetcher
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly EmbeddedCloudflareIpFallback _embedded;
    private readonly ILogger<CloudflareIpRangeFetcher> _logger;
    private readonly IOptions<CloudflareForwardedHeadersOptions> _options;

    public CloudflareIpRangeFetcher(
        IHttpClientFactory httpClientFactory,
        EmbeddedCloudflareIpFallback embedded,
        IOptions<CloudflareForwardedHeadersOptions> options,
        ILogger<CloudflareIpRangeFetcher> logger)
    {
        _httpClientFactory = httpClientFactory;
        _embedded = embedded;
        _options = options;
        _logger = logger;
    }

    internal Task<IReadOnlyList<IPNetwork>> FetchAsync(CancellationToken cancellationToken)
    {
        return FetchInternalAsync(cancellationToken);
    }

    private async Task<IReadOnlyList<IPNetwork>> FetchInternalAsync(CancellationToken cancellationToken)
    {
        try
        {
            HttpClient client = _httpClientFactory.CreateClient(CloudflareForwardedHeadersDefaults.HttpClientName);
            TimeSpan timeout = _options.Value.FetchTimeout;
            using (CancellationTokenSource timeoutCts = new CancellationTokenSource(timeout))
            using (CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token))
            {
                CancellationToken token = linked.Token;
                string v4Body = await GetStringAsync(client, CloudflareForwardedHeadersDefaults.Ipv4Endpoint, token).ConfigureAwait(false);
                string v6Body = await GetStringAsync(client, CloudflareForwardedHeadersDefaults.Ipv6Endpoint, token).ConfigureAwait(false);

                List<string> lines = new List<string>();
                lines.AddRange(SplitLines(v4Body));
                lines.AddRange(SplitLines(v6Body));

                List<IPNetwork> parsed = CidrParser.ParseNetworkLines(lines);
                if (parsed.Count == 0)
                {
                    _logger.LogWarning("Cloudflare IP fetch produced no valid CIDR entries. Using embedded fallback.");
                    return ParseEmbeddedNetworks();
                }

                return parsed;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to fetch Cloudflare IP ranges. Using embedded fallback.");
            return ParseEmbeddedNetworks();
        }
    }

    internal IReadOnlyList<IPNetwork> ParseEmbeddedNetworks()
    {
        IReadOnlyList<string> lines = _embedded.ReadLines();
        List<IPNetwork> parsed = CidrParser.ParseNetworkLines(lines);
        return parsed;
    }

    private static IEnumerable<string> SplitLines(string text)
    {
        if (string.IsNullOrEmpty(text))
        {
            yield break;
        }

        string[] parts = text.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i < parts.Length; i++)
        {
            yield return parts[i];
        }
    }

    private static async Task<string> GetStringAsync(HttpClient client, Uri uri, CancellationToken cancellationToken)
    {
        HttpResponseMessage response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync().ConfigureAwait(false);
    }
}
