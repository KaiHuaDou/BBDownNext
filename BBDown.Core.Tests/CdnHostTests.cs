using System.Collections.Generic;

namespace BBDown.Core.Tests;

public class CdnHostTests
{
    private const string PcdnUrl = "https://p.pcdn.bilibili.com:8080/upgcxcode/11/22/333.flv";
    private const string NormalUrl = "https://upos-sz-upcdnbda2.bilivideo.com/upgcxcode/x.flv";
    private const string AkamaiUrl = "https://upos-hz-mirrorakam.akamaized.net/upgcxcode/x.flv";
    private const string BackupHost = DownloadNodes.DefaultHost;

    [Fact]
    public void Default_ReplacesPcdnUrl( )
    {
        var opt = new DownloadRequest( );
        var clips = new List<string> { PcdnUrl };

        CdnHost.Apply(opt, clips);

        Assert.Contains(BackupHost, clips[0]);
        Assert.DoesNotContain("pcdn", clips[0]);
    }

    [Fact]
    public void Default_ReplacesAkamaiUrl( )
    {
        var opt = new DownloadRequest( );
        var clips = new List<string> { AkamaiUrl };

        CdnHost.Apply(opt, clips);

        Assert.Contains(BackupHost, clips[0]);
        Assert.DoesNotContain("akamaized", clips[0]);
    }

    [Fact]
    public void KeepPcdn_KeepsPcdnUrl_AndForcesNormalHost( )
    {
        var opt = new DownloadRequest { UposHost = UposChoice.KeepPcdn };
        var clips = new List<string> { PcdnUrl, NormalUrl };

        CdnHost.Apply(opt, clips);

        Assert.Equal(PcdnUrl, clips[0]);
        Assert.Contains(BackupHost, clips[1]);
    }

    [Fact]
    public void Keep_KeepsPcdnAndNormalHost( )
    {
        var opt = new DownloadRequest { UposHost = UposChoice.Keep };
        var clips = new List<string> { PcdnUrl, NormalUrl };

        CdnHost.Apply(opt, clips);

        Assert.Equal(PcdnUrl, clips[0]);
        Assert.Equal(NormalUrl, clips[1]);
    }

    [Fact]
    public void NamedNode_ReplacesHost( )
    {
        var opt = new DownloadRequest { UposHost = "[cos]" };
        var clips = new List<string> { NormalUrl };

        CdnHost.Apply(opt, clips);

        Assert.Contains("upos-sz-mirrorcos.bilivideo.com", clips[0]);
    }

    [Fact]
    public void BareHost_ReplacesHostDirectly( )
    {
        var opt = new DownloadRequest { UposHost = "127.0.0.1:8080" };
        var clips = new List<string> { NormalUrl };

        CdnHost.Apply(opt, clips);

        Assert.StartsWith("https://127.0.0.1:8080/", clips[0]);
    }
}
