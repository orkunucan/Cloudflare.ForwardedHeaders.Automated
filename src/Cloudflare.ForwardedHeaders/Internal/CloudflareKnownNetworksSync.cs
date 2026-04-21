namespace Cloudflare.ForwardedHeaders.Internal;

internal static class CloudflareKnownNetworksSync
{
    internal static readonly object LockObject = new object();
}
