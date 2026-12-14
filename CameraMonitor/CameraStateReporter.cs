using System.Security;
using System.Runtime.InteropServices;

namespace CameraMonitor;

internal sealed record MonitorStatus(string Camera, bool? CameraActive, LightColour Light, string? CameraError, string? LightError);

internal sealed class CameraStateReporter(
    Func<IReadOnlyList<string>> read,
    Action<LightColour> setLight,
    TextWriter output,
    TextWriter errors)
{
    private string? lastState;
    private string? lastError;
    private string? lastLightError;

    public MonitorStatus Check(Func<bool> isAway)
    {
        bool active;
        string camera;
        try
        {
            var usage = read();
            active = usage.Count != 0;
            camera = usage.Count == 0
                ? "Camera not reported in use."
                : $"Camera in use by: {string.Join(", ", usage)}";

            if (camera != lastState)
            {
                output.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {camera}");
                lastState = camera;
            }

            lastError = null;
        }
        catch (Exception ex) when (ex is COMException or InvalidOperationException or IOException or UnauthorizedAccessException or SecurityException)
        {
            if (ex.Message != lastError)
            {
                errors.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Camera state unknown: {ex.Message}");
                lastError = ex.Message;
            }

            lastState = null;
            camera = "Camera state unknown.";
            active = true;
        }

        var colour = active ? LightColour.Red : isAway() ? LightColour.Off : LightColour.Green;
        try
        {
            setLight(colour);
            if (lastLightError is not null)
            {
                output.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Blynclight command sent again.");
            }

            lastLightError = null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or TimeoutException)
        {
            if (ex.Message != lastLightError)
            {
                errors.WriteLine($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] Could not update Blynclight: {ex.Message}");
                lastLightError = ex.Message;
            }
        }

        return new MonitorStatus(camera, lastError is null ? active : null, colour, lastError, lastLightError);
    }
}
