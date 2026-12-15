using System.Runtime.InteropServices;
using System.Security;

namespace MicrophoneMonitor;

internal sealed class MicrophoneStateReporter(Func<CaptureState> read, TextWriter output, TextWriter errors)
{
    private string? lastState;
    private string? lastError;

    public bool Check()
    {
        try
        {
            var state = read();
            var message = state.DeviceCount == 0
                ? "No active audio capture devices found."
                : state.Sessions.Count == 0
                    ? "No active audio capture sessions."
                    : $"Audio capture in use by: {string.Join("; ", state.Sessions)}";
            if (message != lastState)
            {
                output.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}");
                lastState = message;
            }
            lastError = null;
            return true;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or IOException or UnauthorizedAccessException or SecurityException)
        {
            if (ex.Message != lastError)
                errors.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Audio capture state unknown: {ex.Message}");
            lastError = ex.Message;
            lastState = null;
            return false;
        }
    }
}
