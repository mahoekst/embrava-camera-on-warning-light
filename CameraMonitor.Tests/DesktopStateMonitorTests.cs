using System.Runtime.InteropServices;

namespace CameraMonitor.Tests;

public sealed class DesktopStateMonitorTests
{
    [Fact]
    public void ProcessesLockAndDisplayNotifications()
    {
        using var monitor = new DesktopStateMonitor();
        var changes = 0;
        monitor.Changed += () => changes++;

        SendMessage(monitor.Handle, 0x02B1, (IntPtr)7, IntPtr.Zero);
        Assert.True(monitor.IsAway);
        SendMessage(monitor.Handle, 0x02B1, (IntPtr)8, IntPtr.Zero);
        Assert.False(monitor.IsAway);

        var setting = new PowerSetting
        {
            Guid = new Guid("2B84C20E-AD23-4DDF-93DB-05FFBD7EFCA5"),
            Length = sizeof(int)
        };
        var buffer = Marshal.AllocHGlobal(Marshal.SizeOf<PowerSetting>());
        try
        {
            Marshal.StructureToPtr(setting, buffer, false);
            SendMessage(monitor.Handle, 0x0218, (IntPtr)0x8013, buffer);
            Assert.True(monitor.IsAway);

            setting.Data = 2;
            Marshal.StructureToPtr(setting, buffer, false);
            SendMessage(monitor.Handle, 0x0218, (IntPtr)0x8013, buffer);
            Assert.False(monitor.IsAway);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }

        Assert.Equal(4, changes);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerSetting
    {
        public Guid Guid;
        public int Length;
        public int Data;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
}
