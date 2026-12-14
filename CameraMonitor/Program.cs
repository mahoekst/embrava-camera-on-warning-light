using CameraMonitor;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var instance = new Mutex(true, @"Local\CameraWarningLight", out var isFirstInstance);
        if (!isFirstInstance)
        {
            MessageBox.Show("Camera Warning Light is already running.", "Camera Warning Light");
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp());
    }
}
