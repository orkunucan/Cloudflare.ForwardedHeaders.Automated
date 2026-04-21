using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cloudflare.ForwardedHeaders.Internal;

internal sealed class CloudflareForwardedHeadersPostConfigure : IPostConfigureOptions<ForwardedHeadersOptions>
{
    private readonly CloudflareIpRangeFetcher _fetcher;
    private readonly ILogger<CloudflareForwardedHeadersPostConfigure> _logger;
    private readonly IOptions<CloudflareForwardedHeadersOptions> _options;

    public CloudflareForwardedHeadersPostConfigure(
        CloudflareIpRangeFetcher fetcher,
        IOptions<CloudflareForwardedHeadersOptions> options,
        ILogger<CloudflareForwardedHeadersPostConfigure> logger)
    {
        _fetcher = fetcher;
        _options = options;
        _logger = logger;
    }

    public void PostConfigure(string name, ForwardedHeadersOptions options)
    {
        if (!string.IsNullOrEmpty(name))
        {
            return;
        }

        if (options == null)
        {
            throw new ArgumentNullException(nameof(options));
        }

        options.ForwardedHeaders |= Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
            | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto;

        TimeSpan timeout = _options.Value.FetchTimeout;
        using (CancellationTokenSource cts = new CancellationTokenSource(timeout))
        {
            try
            {
                Task<IReadOnlyList<IPNetwork>> task = _fetcher.FetchAsync(cts.Token);
                IReadOnlyList<IPNetwork> networks = task.GetAwaiter().GetResult();
                ApplyKnownNetworks(options, networks);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Unexpected error while loading Cloudflare IP ranges during startup. Using embedded fallback.");
                IReadOnlyList<IPNetwork> networks = _fetcher.ParseEmbeddedNetworks();
                ApplyKnownNetworks(options, networks);
            }
        }
    }

    private static void ApplyKnownNetworks(ForwardedHeadersOptions options, IReadOnlyList<IPNetwork> networks)
    {
        lock (CloudflareKnownNetworksSync.LockObject)
        {
            options.KnownNetworks.Clear();
            for (int i = 0; i < networks.Count; i++)
            {
                options.KnownNetworks.Add(networks[i]);
            }
        }
    }
}
