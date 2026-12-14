using Microsoft.Win32;

namespace CameraMonitor;

internal static class GreenBrightnessSettings
{
    private const string KeyName = @"Software\CameraWarningLight";
    private const string ValueName = "GreenBrightness";
    public const int Default = 25;

    public static int Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyName);
        return Parse(key?.GetValue(ValueName));
    }

    public static void Write(int brightness)
    {
        Validate(brightness);
        using var key = Registry.CurrentUser.CreateSubKey(KeyName);
        key.SetValue(ValueName, brightness, RegistryValueKind.DWord);
    }

    internal static int Parse(object? value)
    {
        if (value is null) return Default;
        if (value is int brightness && IsValid(brightness)) return brightness;
        throw new InvalidDataException("The saved green brightness is invalid.");
    }

    public static void Validate(int brightness)
    {
        if (!IsValid(brightness)) throw new ArgumentOutOfRangeException(nameof(brightness));
    }

    private static bool IsValid(int brightness) => brightness is 10 or 25 or 50 or 100;
}
