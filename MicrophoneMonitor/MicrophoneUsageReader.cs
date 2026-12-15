using System.ComponentModel;
using System.Diagnostics;
using NAudio.CoreAudioApi;
using NAudio.CoreAudioApi.Interfaces;

namespace MicrophoneMonitor;

internal sealed record CaptureState(int DeviceCount, IReadOnlyList<string> Sessions);

internal sealed class MicrophoneUsageReader
{
    public CaptureState Read()
    {
        using var enumerator = new MMDeviceEnumerator();
        var devices = enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active);
        var active = new List<string>();
        var deviceCount = devices.Count;

        foreach (var device in devices)
        {
            using (device)
            {
                var sessions = device.AudioSessionManager.Sessions;
                for (var index = 0; index < sessions.Count; index++)
                {
                    using var session = sessions[index];
                    if (session.State != AudioSessionState.AudioSessionStateActive) continue;

                    var pid = session.GetProcessID;
                    active.Add($"{device.FriendlyName}: {DescribeProcess(pid)}");
                }
            }
        }

        return new CaptureState(deviceCount, active.Distinct().OrderBy(value => value, StringComparer.OrdinalIgnoreCase).ToArray());
    }

    private static string DescribeProcess(uint pid)
    {
        if (pid == 0 || pid > int.MaxValue) return $"PID {pid} (process name unavailable)";
        try
        {
            using var process = Process.GetProcessById((int)pid);
            return $"{process.ProcessName} (PID {pid})";
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return $"PID {pid} (process name unavailable)";
        }
    }
}
