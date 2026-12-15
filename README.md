# Embrava Camera On Warning Light

A Windows tray app that turns an Embrava Blynclight Wireless red when a camera is in use and green when Windows reports no camera activity. It works independently of meeting-app presence, so it can also respond to camera use in Discord and browser-based calls.

The app reads Windows camera activity reports. It does not open the camera or capture video.

## Requirements

- Windows 10 version 20H1 or later, or Windows 11, on a version [supported by .NET 10](https://github.com/dotnet/core/blob/main/release-notes/10.0/supported-os.md).
- An Embrava Blynclight Wireless with its USB wireless dongle. The tested dongle has USB vendor ID `2c0d` and product ID `000b`; other models are not supported.
- The [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) to build the app.

## Install from source

Clone this repository and open PowerShell in its directory. Publish to a stable location so the startup entry continues to work:

```powershell
dotnet publish .\CameraMonitor\CameraMonitor.csproj -c Release -o "$env:LOCALAPPDATA\CameraWarningLight"
```

Connect the wireless dongle, switch on the light, then run:

```powershell
& "$env:LOCALAPPDATA\CameraWarningLight\CameraMonitor.exe"
```

The app appears in the Windows notification area, sometimes under the hidden-icons arrow. Right-click its icon to view the camera and light status, enable **Start with Windows**, or exit. Startup is configured for the current Windows user. It is not enabled automatically on first run.

Use **Green brightness** in the tray menu to choose 10%, 25%, 50% or 100%. The default is 25%, and the choice is saved for the current Windows user. The red camera warning remains at full brightness.

## Behaviour

| State | Light | Tray icon |
| --- | --- | --- |
| No camera activity reported | Green | Green |
| No camera activity, and the session is locked or the display is off | Off | Grey |
| Camera activity reported | Red | Red |
| Camera detection error | Red requested | Orange |
| Light control error | Last received colour | Orange |

The app checks for camera activity roughly every two seconds. Each check takes about half a second. Camera activity and detection errors take priority over the locked and display-off states. The app retries light commands if the dongle is disconnected and reports errors in the tray menu and a notification.

When the app exits, the light keeps its last colour. It no longer indicates camera activity until the app runs again.

## Limitations

- Windows reports camera activity, not whether video is being transmitted to another person. Some cameras or applications may not appear in the sensor activity reports.
- Each check is a snapshot. Brief activity between checks can be missed.
- The display-off state follows Windows session display notifications. Manually switching a monitor off may not trigger a notification. Until Windows reports the display state, the app treats it as on.
- If session or display monitoring fails, the tray icon turns orange. The app continues to use any state it can detect.
- The wireless dongle does not confirm whether the light received a command. Keep the light charged, switched on and in range.
- This is an experimental convenience indicator. Do not rely on it as a guaranteed camera warning.
- The app reports browser processes, not the specific tab or website using the camera.

## Development

Run the tests on Windows with the .NET 10 SDK:

```powershell
dotnet test .\CameraMonitor.Tests\CameraMonitor.Tests.csproj
```

To try the separate microphone experiment, run:

```powershell
dotnet run --project .\MicrophoneMonitor\MicrophoneMonitor.csproj
```

It reports changes to active Windows audio capture sessions and does not control the light or record audio. Capture devices can include inputs other than microphones. An app may keep a session active while muted. Press Ctrl+C to stop.

The app uses [kwolo.WebCamInUseChecker](https://www.nuget.org/packages/kwolo.WebCamInUseChecker/) for Windows sensor activity reports and [HidSharp](https://www.nuget.org/packages/HidSharp/) for USB communication. The Blynclight command format is documented by the [BusyLight project](https://github.com/immersedone/busylight-desktop/blob/master/docs/devices/embrava.md).

This project is independent and is not affiliated with Embrava.

## Licence

[MIT](LICENSE)
