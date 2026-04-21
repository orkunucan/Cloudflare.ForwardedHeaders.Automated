using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Cloudflare.ForwardedHeaders.Internal;

internal sealed class CloudflareKnownNetworksRefresher : BackgroundService
{
    private readonly CloudflareIpRangeFetcher _fetcher;
    private readonly ILogger<CloudflareKnownNetworksRefresher> _logger;
    private readonly IOptions<CloudflareForwardedHeadersOptions> _packageOptions;
    private readonly IOptions<ForwardedHeadersOptions> _forwardedHeadersOptions;

    public CloudflareKnownNetworksRefresher(
        CloudflareIpRangeFetcher fetcher,
        IOptions<ForwardedHeadersOptions> forwardedHeadersOptions,
        IOptions<CloudflareForwardedHeadersOptions> packageOptions,
        ILogger<CloudflareKnownNetworksRefresher> logger)
    {
        _fetcher = fetcher;
        _forwardedHeadersOptions = forwardedHeadersOptions;
        _packageOptions = packageOptions;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        TimeSpan? refreshInterval = _packageOptions.Value.RefreshInterval;
        if (refreshInterval == null || refreshInterval.Value <= TimeSpan.Zero)
        {
            return;
        }

        TimeSpan interval = refreshInterval.Value;

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, stoppingToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                return;
            }

            try
            {
                TimeSpan fetchTimeout = _packageOptions.Value.FetchTimeout;
                using (CancellationTokenSource cts = new CancellationTokenSource(fetchTimeout))
                using (CancellationTokenSource linked = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken, cts.Token))
                {
                    IReadOnlyList<IPNetwork> networks = await _fetcher.FetchAsync(linked.Token).ConfigureAwait(false);
                    ForwardedHeadersOptions options = _forwardedHeadersOptions.Value;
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
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Background refresh of Cloudflare known networks failed.");
            }
        }
    }
}
