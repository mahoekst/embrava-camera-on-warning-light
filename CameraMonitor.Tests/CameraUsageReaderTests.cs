using Kwolo.WebCamInUseChecker.Models;

namespace CameraMonitor.Tests;

public sealed class CameraUsageReaderTests
{
    [Fact]
    public void SortsApplicationsSoChangesInReportOrderDoNotChangeOutput()
    {
        var chrome = new WebCamApp { AppName = "chrome" };
        var discord = new WebCamApp { AppName = "discord" };

        var first = CameraUsageReader.FormatApps([chrome, discord]);
        var second = CameraUsageReader.FormatApps([discord, chrome]);

        Assert.Equal(first, second);
    }
}
