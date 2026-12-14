using Kwolo.WebCamInUseChecker;
using Kwolo.WebCamInUseChecker.Models;

namespace CameraMonitor;

internal sealed class CameraUsageReader
{
    private readonly WebCamAppChecker checker = new();

    public IReadOnlyList<string> Read() => FormatApps(checker.GetAppsUsingCamera());

    internal static IReadOnlyList<string> FormatApps(IEnumerable<WebCamApp> apps) =>
        apps.Select(app => $"{app.AppAsFilePath ?? app.AppName} (PID {app.ProcessId})")
            .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            .ToArray();
}
