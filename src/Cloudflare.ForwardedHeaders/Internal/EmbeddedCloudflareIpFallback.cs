using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace Cloudflare.ForwardedHeaders.Internal;

internal sealed class EmbeddedCloudflareIpFallback
{
    internal const string ResourceName = "Cloudflare.ForwardedHeaders.Resources.cloudflare-ip-ranges.embedded.txt";

    internal IReadOnlyList<string> ReadLines()
    {
        Assembly assembly = typeof(EmbeddedCloudflareIpFallback).GetTypeInfo().Assembly;
        using (Stream? stream = assembly.GetManifestResourceStream(ResourceName))
        {
            if (stream == null)
            {
                throw new InvalidOperationException("Embedded Cloudflare IP fallback resource is missing: " + ResourceName);
            }

            using (StreamReader reader = new StreamReader(stream))
            {
                string content = reader.ReadToEnd();
                if (string.IsNullOrWhiteSpace(content))
                {
                    return new string[0];
                }

                string[] parts = content.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                return parts;
            }
        }
    }
}
