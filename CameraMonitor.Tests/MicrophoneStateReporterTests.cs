using MicrophoneMonitor;

namespace CameraMonitor.Tests;

public sealed class MicrophoneStateReporterTests
{
    [Fact]
    public void ReportsChangesAndRecoversAfterAnError()
    {
        var state = new CaptureState(1, []);
        var fail = false;
        using var output = new StringWriter();
        using var errors = new StringWriter();
        var reporter = new MicrophoneStateReporter(
            () => fail ? throw new IOException("Audio unavailable") : state, output, errors);

        reporter.Check();
        reporter.Check();
        state = new CaptureState(1, ["Microphone: browser (PID 42)"]);
        reporter.Check();
        fail = true;
        reporter.Check();
        reporter.Check();
        fail = false;
        reporter.Check();
        state = new CaptureState(0, []);
        reporter.Check();

        var lines = output.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(4, lines.Length);
        Assert.Contains("No active audio capture sessions", lines[0]);
        Assert.Contains("Microphone: browser (PID 42)", lines[1]);
        Assert.Contains("Microphone: browser (PID 42)", lines[2]);
        Assert.Contains("No active audio capture devices found", lines[3]);
        Assert.Single(errors.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains("Audio capture state unknown: Audio unavailable", errors.ToString());
    }
}
