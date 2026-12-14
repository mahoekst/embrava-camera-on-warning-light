using HidSharp;

namespace CameraMonitor;

internal enum LightColour { Off, Green, Red }

internal sealed class Blynclight
{
    private volatile int greenBrightness = GreenBrightnessSettings.Default;

    public int GreenBrightness
    {
        get => greenBrightness;
        set
        {
            GreenBrightnessSettings.Validate(value);
            greenBrightness = value;
        }
    }

    public void SetColour(LightColour colour)
    {
        var devices = DeviceList.Local.GetHidDevices(0x2c0d, 0x000b).ToArray();
        if (devices.Length != 1)
        {
            throw new IOException($"Expected one Blynclight Wireless dongle; found {devices.Length}.");
        }

        var device = devices[0];
        var length = device.GetMaxOutputReportLength();
        if (length < 9)
        {
            throw new IOException($"Unexpected Blynclight output report length: {length}.");
        }

        var report = CreateReport(colour, length, greenBrightness);
        using var stream = device.Open();
        stream.WriteTimeout = 2000;
        stream.Write(report);
    }

    internal static byte[] CreateReport(LightColour colour, int length, int greenBrightness)
    {
        GreenBrightnessSettings.Validate(greenBrightness);
        var report = new byte[length];
        switch (colour)
        {
            case LightColour.Red:
                report[1] = 255;
                break;
            case LightColour.Green:
                report[3] = (byte)((greenBrightness * 255 + 50) / 100);
                break;
            case LightColour.Off:
                report[4] = 1;
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(colour));
        }
        report[7] = 255;
        report[8] = 34;

        return report;
    }
}
