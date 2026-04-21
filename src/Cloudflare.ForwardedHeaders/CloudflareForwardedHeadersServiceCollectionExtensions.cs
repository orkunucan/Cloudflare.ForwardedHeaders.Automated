using System;
using System.Net.Http;
using System.Reflection;
using Cloudflare.ForwardedHeaders.Internal;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Cloudflare.ForwardedHeaders;

/// <summary>
/// Extension methods for registering Cloudflare forwarded headers integration.
/// </summary>
public static class CloudflareForwardedHeadersServiceCollectionExtensions
{
    /// <summary>
    /// Registers forwarded headers processing, downloads Cloudflare IP ranges into
    /// <see cref="ForwardedHeadersOptions.KnownNetworks"/>, and optionally registers a background refresh loop.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/>.</param>
    /// <param name="configure">Optional configuration delegate for <see cref="CloudflareForwardedHeadersOptions"/>.</param>
    /// <returns>The same <see cref="IServiceCollection"/> instance.</returns>
    public static IServiceCollection AddCloudflareForwardedHeaders(
        this IServiceCollection services,
        Action<CloudflareForwardedHeadersOptions> configure)
    {
        if (services == null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        if (configure == null)
        {
            throw new ArgumentNullException(nameof(configure));
        }

        return AddCloudflareForwardedHeadersCore(services, configure);
    }

    /// <summary>
    /// Registers forwarded headers processing, downloads Cloudflare IP ranges into
    /// <see cref="ForwardedHeadersOptions.KnownNetworks"/>, and optionally registers a background refresh loop.
    /// </summary>
    /// <param name="services">The <see cref="IServiceCollection"/>.</param>
    /// <returns>The same <see cref="IServiceCollection"/> instance.</returns>
    public static IServiceCollection AddCloudflareForwardedHeaders(this IServiceCollection services)
    {
        if (services == null)
        {
            throw new ArgumentNullException(nameof(services));
        }

        return AddCloudflareForwardedHeadersCore(services, null);
    }

    private static IServiceCollection AddCloudflareForwardedHeadersCore(
        IServiceCollection services,
        Action<CloudflareForwardedHeadersOptions>? configure)
    {
        // Microsoft.AspNetCore.HttpOverrides 2.x does not ship IServiceCollection.AddForwardedHeaders();
        // Register ForwardedHeadersOptions so UseForwardedHeaders() can resolve IOptions<ForwardedHeadersOptions>.
        services.Configure<ForwardedHeadersOptions>(_ => { });

        if (configure == null)
        {
            services.Configure<CloudflareForwardedHeadersOptions>(_ => { });
        }
        else
        {
            services.Configure(configure);
        }

        services.AddSingleton<EmbeddedCloudflareIpFallback>();
        services.AddSingleton<CloudflareIpRangeFetcher>();

        services.AddHttpClient(CloudflareForwardedHeadersDefaults.HttpClientName, (serviceProvider, client) =>
        {
            Assembly assembly = typeof(CloudflareForwardedHeadersServiceCollectionExtensions).GetTypeInfo().Assembly;
            string version = assembly.GetName().Version?.ToString() ?? "1.0.0";
            client.DefaultRequestHeaders.TryAddWithoutValidation("User-Agent", "Cloudflare.ForwardedHeaders/" + version);
            client.Timeout = System.Threading.Timeout.InfiniteTimeSpan;
        });

        services.AddSingleton<IPostConfigureOptions<ForwardedHeadersOptions>, CloudflareForwardedHeadersPostConfigure>();
        services.AddHostedService<CloudflareKnownNetworksRefresher>();

        return services;
    }
}
