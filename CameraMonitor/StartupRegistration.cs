using Microsoft.Win32;

namespace CameraMonitor;

internal static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string Name = "CameraWarningLight";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return string.Equals(key?.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase);
    }

    public static void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (enabled)
        {
            key.SetValue(Name, Command);
        }
        else if (IsEnabled())
        {
            key.DeleteValue(Name, throwOnMissingValue: false);
        }
    }

    private static string Command =>
        $"\"{Environment.ProcessPath ?? throw new InvalidOperationException("Cannot determine the application path.")}\"";
}
