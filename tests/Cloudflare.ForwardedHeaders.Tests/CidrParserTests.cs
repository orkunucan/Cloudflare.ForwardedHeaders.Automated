using System.Collections.Generic;
using System.Net.Sockets;
using Cloudflare.ForwardedHeaders.Internal;
using Microsoft.AspNetCore.HttpOverrides;
using Xunit;

namespace Cloudflare.ForwardedHeaders.Tests;

public sealed class CidrParserTests
{
    [Fact]
    public void TryParseCidr_ipv4_valid_parses_prefix_and_length()
    {
        bool ok = CidrParser.TryParseCidr("173.245.48.0/20", out IPNetwork? network);
        Assert.True(ok);
        Assert.NotNull(network);
        Assert.Equal(AddressFamily.InterNetwork, network!.Prefix.AddressFamily);
        Assert.Equal(20, network.PrefixLength);
    }

    [Fact]
    public void TryParseCidr_ipv6_valid_parses_prefix_and_length()
    {
        bool ok = CidrParser.TryParseCidr("2400:cb00::/32", out IPNetwork? network);
        Assert.True(ok);
        Assert.NotNull(network);
        Assert.Equal(AddressFamily.InterNetworkV6, network!.Prefix.AddressFamily);
        Assert.Equal(32, network.PrefixLength);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("# comment")]
    [InlineData("not-a-cidr")]
    [InlineData("10.0.0.0")]
    [InlineData("10.0.0.0/99")]
    [InlineData("::/200")]
    public void TryParseCidr_invalid_returns_false(string line)
    {
        bool ok = CidrParser.TryParseCidr(line, out IPNetwork? network);
        Assert.False(ok);
        Assert.Null(network);
    }

    [Fact]
    public void ParseNetworkLines_skips_invalid_and_keeps_valid()
    {
        string[] lines = new string[]
        {
            "173.245.48.0/20",
            "bad",
            "2400:cb00::/32",
        };

        List<IPNetwork> parsed = CidrParser.ParseNetworkLines(lines);
        Assert.Equal(2, parsed.Count);
    }
}
