using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Cloudflare.ForwardedHeaders.Internal;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Xunit;

namespace Cloudflare.ForwardedHeaders.Tests;

public sealed class CloudflareIpRangeFetcherTests
{
    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly System.Net.HttpStatusCode _v4Status;
        private readonly string _v4Body;
        private readonly System.Net.HttpStatusCode _v6Status;
        private readonly string _v6Body;

        public StubHandler(
            System.Net.HttpStatusCode v4Status,
            string v4Body,
            System.Net.HttpStatusCode v6Status,
            string v6Body)
        {
            _v4Status = v4Status;
            _v4Body = v4Body;
            _v6Status = v6Status;
            _v6Body = v6Body;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            string? url = request.RequestUri?.AbsoluteUri;
            if (url != null && url.Contains("ips-v4", System.StringComparison.Ordinal))
            {
                HttpResponseMessage response = new HttpResponseMessage(_v4Status)
                {
                    Content = new StringContent(_v4Body),
                };
                return Task.FromResult(response);
            }

            if (url != null && url.Contains("ips-v6", System.StringComparison.Ordinal))
            {
                HttpResponseMessage response = new HttpResponseMessage(_v6Status)
                {
                    Content = new StringContent(_v6Body),
                };
                return Task.FromResult(response);
            }

            return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.NotFound));
        }
    }

    [Fact]
    public async Task FetchAsync_success_merges_v4_and_v6()
    {
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory, LoggerFactory>();
        services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
        services.AddSingleton<EmbeddedCloudflareIpFallback>();
        services.Configure<CloudflareForwardedHeadersOptions>(o =>
        {
            o.FetchTimeout = System.TimeSpan.FromSeconds(5);
        });
        services.AddHttpClient(CloudflareForwardedHeadersDefaults.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StubHandler(
                System.Net.HttpStatusCode.OK,
                "173.245.48.0/20\n",
                System.Net.HttpStatusCode.OK,
                "2400:cb00::/32\n"));
        services.AddSingleton<CloudflareIpRangeFetcher>();

        ServiceProvider provider = services.BuildServiceProvider();
        CloudflareIpRangeFetcher fetcher = provider.GetRequiredService<CloudflareIpRangeFetcher>();

        IReadOnlyList<IPNetwork> networks = await fetcher.FetchAsync(CancellationToken.None);

        Assert.Equal(2, networks.Count);
    }

    [Fact]
    public async Task FetchAsync_http_failure_falls_back_to_embedded()
    {
        ServiceCollection services = new ServiceCollection();
        services.AddSingleton<ILoggerFactory, LoggerFactory>();
        services.AddSingleton(typeof(ILogger<>), typeof(Logger<>));
        services.AddSingleton<EmbeddedCloudflareIpFallback>();
        services.Configure<CloudflareForwardedHeadersOptions>(o =>
        {
            o.FetchTimeout = System.TimeSpan.FromSeconds(5);
        });
        services.AddHttpClient(CloudflareForwardedHeadersDefaults.HttpClientName)
            .ConfigurePrimaryHttpMessageHandler(() => new StubHandler(
                System.Net.HttpStatusCode.NotFound,
                string.Empty,
                System.Net.HttpStatusCode.NotFound,
                string.Empty));
        services.AddSingleton<CloudflareIpRangeFetcher>();

        ServiceProvider provider = services.BuildServiceProvider();
        CloudflareIpRangeFetcher fetcher = provider.GetRequiredService<CloudflareIpRangeFetcher>();

        IReadOnlyList<IPNetwork> networks = await fetcher.FetchAsync(CancellationToken.None);

        EmbeddedCloudflareIpFallback embedded = provider.GetRequiredService<EmbeddedCloudflareIpFallback>();
        IReadOnlyList<string> embeddedLines = embedded.ReadLines();
        List<IPNetwork> expected = CidrParser.ParseNetworkLines(embeddedLines);

        Assert.Equal(expected.Count, networks.Count);
    }
}
