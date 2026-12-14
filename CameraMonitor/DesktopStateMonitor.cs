using System.ComponentModel;
using System.Runtime.InteropServices;

namespace CameraMonitor;

internal sealed class DesktopStateMonitor : NativeWindow, IDisposable
{
    private const int WmPowerBroadcast = 0x0218;
    private const int PowerSettingChange = 0x8013;
    private const int WmSessionChange = 0x02B1;
    private const int SessionLock = 0x7;
    private const int SessionUnlock = 0x8;
    private static readonly Guid DisplayStatus = new("2B84C20E-AD23-4DDF-93DB-05FFBD7EFCA5");
    private IntPtr powerNotification;
    private bool sessionRegistered;

    private volatile bool locked;
    private volatile bool displayOff;
    private string? sessionError;
    private string? displayError;

    public bool IsAway => locked || displayOff;
    public string? Error => sessionError is null ? displayError
        : displayError is null ? sessionError : $"{sessionError} {displayError}";
    public event Action? Changed;

    public DesktopStateMonitor()
    {
        CreateHandle(new CreateParams());
        var guid = DisplayStatus;
        powerNotification = RegisterPowerSettingNotification(Handle, ref guid, 0);
        if (powerNotification == IntPtr.Zero)
        {
            displayError = $"Display monitoring unavailable: {new Win32Exception(Marshal.GetLastWin32Error()).Message}";
        }

        sessionRegistered = WTSRegisterSessionNotification(Handle, 0);
        if (!sessionRegistered)
        {
            sessionError = $"Session monitoring unavailable: {new Win32Exception(Marshal.GetLastWin32Error()).Message}";
            return;
        }

        try
        {
            locked = GetSessionLocked();
        }
        catch (Win32Exception ex)
        {
            sessionError = $"Could not read session state: {ex.Message}";
        }
    }

    protected override void WndProc(ref Message message)
    {
        if (message.Msg == WmSessionChange)
        {
            if (message.WParam.ToInt32() is SessionLock or SessionUnlock)
            {
                locked = message.WParam.ToInt32() == SessionLock;
                sessionError = null;
                Changed?.Invoke();
            }
        }
        else if (message.Msg == WmPowerBroadcast && message.WParam.ToInt32() == PowerSettingChange && message.LParam != IntPtr.Zero)
        {
            var setting = Marshal.PtrToStructure<PowerBroadcastSetting>(message.LParam);
            if (setting.PowerSetting == DisplayStatus && setting.DataLength >= sizeof(int))
            {
                var state = Marshal.ReadInt32(message.LParam, Marshal.SizeOf<PowerBroadcastSetting>());
                if (state is >= 0 and <= 2)
                {
                    displayOff = state == 0;
                    Changed?.Invoke();
                }
            }
        }

        base.WndProc(ref message);
    }

    private static bool GetSessionLocked()
    {
        if (!WTSQuerySessionInformation(IntPtr.Zero, -1, 25, out var buffer, out var length))
        {
            throw new Win32Exception(Marshal.GetLastWin32Error());
        }

        try
        {
            var dataOffset = Marshal.OffsetOf<SessionInfo>(nameof(SessionInfo.Data)).ToInt32();
            var flagsOffset = dataOffset + Marshal.OffsetOf<SessionData>(nameof(SessionData.Flags)).ToInt32();
            if (length < flagsOffset + sizeof(int) || Marshal.ReadInt32(buffer) != 1)
            {
                throw new Win32Exception("Windows returned an invalid session state.");
            }

            return Marshal.ReadInt32(buffer, flagsOffset) switch
            {
                0 => true,
                1 => false,
                _ => throw new Win32Exception("Windows did not report whether the session is locked.")
            };
        }
        finally
        {
            WTSFreeMemory(buffer);
        }
    }

    public void Dispose()
    {
        if (sessionRegistered) WTSUnRegisterSessionNotification(Handle);
        if (powerNotification != IntPtr.Zero) UnregisterPowerSettingNotification(powerNotification);
        DestroyHandle();
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerBroadcastSetting
    {
        public Guid PowerSetting;
        public int DataLength;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SessionInfo
    {
        public int Level;
        public SessionData Data;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct SessionData
    {
        public int SessionId;
        public int State;
        public int Flags;
        // The native union includes 8-byte-aligned LARGE_INTEGER fields.
        public long Alignment;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr RegisterPowerSettingNotification(IntPtr recipient, ref Guid setting, int flags);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterPowerSettingNotification(IntPtr handle);
    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSRegisterSessionNotification(IntPtr window, int flags);
    [DllImport("wtsapi32.dll", SetLastError = true)]
    private static extern bool WTSUnRegisterSessionNotification(IntPtr window);
    [DllImport("wtsapi32.dll", EntryPoint = "WTSQuerySessionInformationW", SetLastError = true)]
    private static extern bool WTSQuerySessionInformation(IntPtr server, int sessionId, int infoClass, out IntPtr buffer, out int bytesReturned);
    [DllImport("wtsapi32.dll")]
    private static extern void WTSFreeMemory(IntPtr buffer);
}
