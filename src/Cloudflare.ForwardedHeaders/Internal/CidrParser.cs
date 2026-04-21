using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Microsoft.AspNetCore.HttpOverrides;

namespace Cloudflare.ForwardedHeaders.Internal;

internal static class CidrParser
{
    internal static bool TryParseCidr(string line, out IPNetwork? network)
    {
        network = null;

        if (string.IsNullOrWhiteSpace(line))
        {
            return false;
        }

        string trimmed = line.Trim();
        if (trimmed.Length == 0 || trimmed[0] == '#')
        {
            return false;
        }

        int slashIndex = trimmed.IndexOf('/');
        if (slashIndex <= 0 || slashIndex >= trimmed.Length - 1)
        {
            return false;
        }

        string addrPart = trimmed.Substring(0, slashIndex);
        string prefixPart = trimmed.Substring(slashIndex + 1);

        if (!IPAddress.TryParse(addrPart, out IPAddress? address) || address == null)
        {
            return false;
        }

        if (!int.TryParse(prefixPart, out int prefixLength))
        {
            return false;
        }

        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            if (prefixLength < 0 || prefixLength > 32)
            {
                return false;
            }
        }
        else if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            if (prefixLength < 0 || prefixLength > 128)
            {
                return false;
            }
        }
        else
        {
            return false;
        }

        network = new IPNetwork(address, prefixLength);
        return true;
    }

    internal static List<IPNetwork> ParseNetworkLines(IEnumerable<string> lines)
    {
        List<IPNetwork> list = new List<IPNetwork>();
        foreach (string line in lines)
        {
            if (TryParseCidr(line, out IPNetwork? network) && network != null)
            {
                list.Add(network);
            }
        }

        return list;
    }
}
