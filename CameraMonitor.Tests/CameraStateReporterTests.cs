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
        var lightStates = new List<LightColour>();
        var reporter = new CameraStateReporter(() => apps, lightStates.Add, output, errors);

        var idle = reporter.Check(() => false);
        reporter.Check(() => false);
        apps = ["browser.exe"];
        var active = reporter.Check(() => false);
        apps = ["browser.exe", "discord.exe"];
        reporter.Check(() => false);
        apps = [];
        reporter.Check(() => false);

        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, lines.Length);
        Assert.Contains("Camera not reported in use.", lines[0]);
        Assert.Contains("Camera in use by: browser.exe", lines[1]);
        Assert.Contains("Camera in use by: browser.exe, discord.exe", lines[2]);
        Assert.Contains("Camera not reported in use.", lines[3]);
        Assert.Equal("", errors.ToString());
        Assert.Equal([LightColour.Green, LightColour.Green, LightColour.Red, LightColour.Red, LightColour.Green], lightStates);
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
        var lightStates = new List<LightColour>();
        var reporter = new CameraStateReporter(
            () => fail ? throw failure : [],
            lightStates.Add,
            output,
            errors);

        reporter.Check(() => false);
        fail = true;
        var failed = reporter.Check(() => false);
        reporter.Check(() => false);
        fail = false;
        var recovered = reporter.Check(() => false);

        Assert.Equal(2, output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries).Length);
        var error = Assert.Single(errors.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("Camera state unknown:", error);
        Assert.Contains(sensorError ? "Sensor unavailable" : "Registry unavailable", error);
        Assert.Equal([LightColour.Green, LightColour.Red, LightColour.Red, LightColour.Green], lightStates);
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
            colour =>
            {
                Assert.Equal(LightColour.Red, colour);
                calls++;
                if (fail) throw new IOException("Dongle disconnected");
            },
            output,
            errors);

        var failed = reporter.Check(() => false);
        reporter.Check(() => false);
        fail = false;
        var recovered = reporter.Check(() => false);

        Assert.Equal(3, calls);
        Assert.Single(errors.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("Could not update Blynclight", errors.ToString());
        Assert.Contains("Blynclight command sent again.", output.ToString());
        Assert.DoesNotContain("Camera state unknown", errors.ToString());
        Assert.True(failed.CameraActive);
        Assert.Equal("Dongle disconnected", failed.LightError);
        Assert.Null(recovered.LightError);
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(true, true)]
    public void AwayStatesTurnOffOnlyAnIdleCamera(bool locked, bool displayOff)
    {
        var active = false;
        var failed = false;
        var colours = new List<LightColour>();
        var reporter = new CameraStateReporter(
            () => failed ? throw new IOException("Sensor unavailable") : active ? ["browser.exe"] : [],
            colours.Add, TextWriter.Null, TextWriter.Null);

        bool IsAway() => locked || displayOff;
        reporter.Check(IsAway);
        active = true;
        reporter.Check(IsAway);
        failed = true;
        reporter.Check(IsAway);
        active = false;
        failed = false;
        reporter.Check(IsAway);

        var idle = locked || displayOff ? LightColour.Off : LightColour.Green;
        Assert.Equal([idle, LightColour.Red, LightColour.Red, idle], colours);
    }

    [Fact]
    public void ReadsAwayStateAfterCameraCheck()
    {
        var away = false;
        var colours = new List<LightColour>();
        var reporter = new CameraStateReporter(
            () => { away = true; return []; },
            colours.Add, TextWriter.Null, TextWriter.Null);

        reporter.Check(() => away);

        Assert.Equal([LightColour.Off], colours);
    }

    [Fact]
    public void OffCommandUsesTheBlynclightOffFlag()
    {
        Assert.Equal(new byte[] { 0, 0, 0, 0, 1, 0, 0, 255, 34 }, Blynclight.CreateReport(LightColour.Off, 9, 25));
    }

    [Theory]
    [InlineData(10, 26)]
    [InlineData(25, 64)]
    [InlineData(50, 128)]
    [InlineData(100, 255)]
    public void BrightnessControlsOnlyTheGreenCommand(int brightness, byte expectedGreen)
    {
        Assert.Equal(new byte[] { 0, 0, 0, expectedGreen, 0, 0, 0, 255, 34 }, Blynclight.CreateReport(LightColour.Green, 9, brightness));
        Assert.Equal(new byte[] { 0, 255, 0, 0, 0, 0, 0, 255, 34 }, Blynclight.CreateReport(LightColour.Red, 9, brightness));
    }

    [Fact]
    public void BrightnessSettingsRejectInvalidSavedValues()
    {
        Assert.Equal(25, GreenBrightnessSettings.Parse(null));
        Assert.Equal(50, GreenBrightnessSettings.Parse(50));
        Assert.Throws<InvalidDataException>(() => GreenBrightnessSettings.Parse(0));
        Assert.Throws<InvalidDataException>(() => GreenBrightnessSettings.Parse("50"));
    }
}
