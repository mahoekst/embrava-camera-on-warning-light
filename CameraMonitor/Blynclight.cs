using HidSharp;

namespace CameraMonitor;

internal sealed class Blynclight
{
    public void SetCameraActive(bool active)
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

        var report = new byte[length];
        report[active ? 1 : 3] = 255;
        report[7] = 255;
        report[8] = 34;

        using var stream = device.Open();
        stream.WriteTimeout = 2000;
        stream.Write(report);
    }
}
