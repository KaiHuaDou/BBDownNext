using System;
using System.Linq;

using BBDown.Core.Download;

namespace BBDown.Core.Tests;

public class DownloadNodesTests
{
    [Theory]
    [InlineData("", UposChoice.Custom, DownloadNodes.DefaultHost)]
    [InlineData("  ", UposChoice.Custom, DownloadNodes.DefaultHost)]
    [InlineData("[coso1]", UposChoice.Custom, DownloadNodes.DefaultHost)]
    [InlineData("[keep]", UposChoice.Keep, "")]
    [InlineData("[KEEP-PCDN]", UposChoice.KeepPcdn, "")]
    [InlineData("[cos]", UposChoice.Custom, "upos-sz-mirrorcos.bilivideo.com")]
    [InlineData("[COS]", UposChoice.Custom, "upos-sz-mirrorcos.bilivideo.com")]
    [InlineData("[akamai]", UposChoice.Custom, "upos-hz-mirrorakam.akamaized.net")]
    [InlineData("upos-sz-mirrorali.bilivideo.com", UposChoice.Custom, "upos-sz-mirrorali.bilivideo.com")]
    [InlineData("127.0.0.1:8080", UposChoice.Custom, "127.0.0.1:8080")]
    public void Parse_ValidValue_ReturnsChoice(string value, string mode, string host)
    {
        var choice = DownloadNodes.Parse(value, out var error);

        Assert.Null(error);
        Assert.Equal(mode, choice.Mode);
        Assert.Equal(host, choice.Host);
    }

    [Theory]
    [InlineData("[unknown]")]
    [InlineData("[cos")]
    [InlineData("cos")]
    [InlineData("https://example.com/")]
    [InlineData("example.com/path")]
    [InlineData("example.com#frag")]
    [InlineData("127.0.0.1:8080$&")]
    public void Parse_InvalidValue_ReturnsError(string value)
    {
        var choice = DownloadNodes.Parse(value, out var error);

        Assert.Equal(default, choice);
        Assert.NotNull(error);
    }

    [Fact]
    public void All_NodeIdsAreUnique( )
    {
        var ids = DownloadNodes.All.Select(node => node.Id);
        Assert.Equal(DownloadNodes.All.Count, ids.Distinct(StringComparer.OrdinalIgnoreCase).Count( ));
    }
}
