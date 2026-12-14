using System.Runtime.InteropServices;

namespace CameraMonitor.Tests;

public sealed class CameraStateReporterTests
{
    [Fact]
    public void ReportsInitialStateAndChangesOnly()
    {
        IReadOnlyList<string> apps = [];
        using var output = new StringWriter();
        using var errors = new StringWriter();
        var lightStates = new List<bool>();
        var reporter = new CameraStateReporter(() => apps, lightStates.Add, output, errors);

        var idle = reporter.Check();
        reporter.Check();
        apps = ["browser.exe"];
        var active = reporter.Check();
        apps = ["browser.exe", "discord.exe"];
        reporter.Check();
        apps = [];
        reporter.Check();

        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, lines.Length);
        Assert.Contains("Camera not reported in use.", lines[0]);
        Assert.Contains("Camera in use by: browser.exe", lines[1]);
        Assert.Contains("Camera in use by: browser.exe, discord.exe", lines[2]);
        Assert.Contains("Camera not reported in use.", lines[3]);
        Assert.Equal("", errors.ToString());
        Assert.Equal([false, false, true, true, false], lightStates);
        Assert.False(idle.CameraActive);
        Assert.True(active.CameraActive);
        Assert.Null(active.LightError);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReportsAnErrorOnceAndReportsStateAgainAfterRecovery(bool sensorError)
    {
        var fail = false;
        Exception failure = sensorError
            ? new COMException("Sensor unavailable")
            : new IOException("Registry unavailable");
        using var output = new StringWriter();
        using var errors = new StringWriter();
        var lightStates = new List<bool>();
        var reporter = new CameraStateReporter(
            () => fail ? throw failure : [],
            lightStates.Add,
            output,
            errors);

        reporter.Check();
        fail = true;
        var failed = reporter.Check();
        reporter.Check();
        fail = false;
        var recovered = reporter.Check();

        Assert.Equal(2, output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Length);
        var error = Assert.Single(errors.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("Camera state unknown:", error);
        Assert.Contains(sensorError ? "Sensor unavailable" : "Registry unavailable", error);
        Assert.Equal([false, true, true, false], lightStates);
        Assert.Null(failed.CameraActive);
        Assert.NotNull(failed.CameraError);
        Assert.False(recovered.CameraActive);
    }

    [Fact]
    public void RetriesLightFailuresWithoutChangingCameraState()
    {
        var fail = true;
        var calls = 0;
        using var output = new StringWriter();
        using var errors = new StringWriter();
        var reporter = new CameraStateReporter(
            () => ["browser.exe"],
            active =>
            {
                Assert.True(active);
                calls++;
                if (fail) throw new IOException("Dongle disconnected");
            },
            output,
            errors);

        var failed = reporter.Check();
        reporter.Check();
        fail = false;
        var recovered = reporter.Check();

        Assert.Equal(3, calls);
        Assert.Single(errors.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("Could not update Blynclight", errors.ToString());
        Assert.Contains("Blynclight command sent again.", output.ToString());
        Assert.DoesNotContain("Camera state unknown", errors.ToString());
        Assert.True(failed.CameraActive);
        Assert.Equal("Dongle disconnected", failed.LightError);
        Assert.Null(recovered.LightError);
    }
}
