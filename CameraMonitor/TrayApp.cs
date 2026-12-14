using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Security;

namespace CameraMonitor;

internal sealed class TrayApp : ApplicationContext
{
    private readonly NotifyIcon tray;
    private readonly ContextMenuStrip menu;
    private readonly ToolStripMenuItem cameraItem = new("Checking camera...") { Enabled = false };
    private readonly ToolStripMenuItem lightItem = new("Checking light...") { Enabled = false };
    private readonly ToolStripMenuItem desktopItem = new("Checking session...") { Enabled = false };
    private readonly ToolStripMenuItem brightnessItem = new("Green brightness");
    private readonly ToolStripMenuItem startupItem = new("Start with Windows");
    private readonly System.Windows.Forms.Timer timer = new() { Interval = 2000 };
    private readonly CameraStateReporter reporter;
    private readonly Blynclight light = new();
    private readonly DesktopStateMonitor desktop = new();
    private readonly Icon idleIcon = MakeIcon(Color.ForestGreen);
    private readonly Icon activeIcon = MakeIcon(Color.Firebrick);
    private readonly Icon errorIcon = MakeIcon(Color.DarkOrange);
    private readonly Icon awayIcon = MakeIcon(Color.Gray);
    private Task<MonitorStatus>? pending;
    private bool recheckRequested;
    private string? lastWarning;
    private string? settingsError;
    private bool closing;

    public TrayApp()
    {
        var reader = new CameraUsageReader();
        try
        {
            light.GreenBrightness = GreenBrightnessSettings.Read();
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or SecurityException)
        {
            settingsError = $"Could not read green brightness; using 25%: {ex.Message}";
        }
        reporter = new CameraStateReporter(reader.Read, light.SetColour, TextWriter.Null, TextWriter.Null);

        menu = new ContextMenuStrip();
        menu.Items.Add(cameraItem);
        menu.Items.Add(lightItem);
        menu.Items.Add(desktopItem);
        menu.Items.Add(new ToolStripSeparator());
        foreach (var brightness in new[] { 10, 25, 50, 100 })
        {
            var item = new ToolStripMenuItem($"{brightness}%") { Tag = brightness };
            item.Click += (_, _) => SetGreenBrightness(brightness);
            brightnessItem.DropDownItems.Add(item);
        }
        menu.Items.Add(brightnessItem);
        menu.Items.Add(startupItem);
        menu.Items.Add("Exit", null, async (_, _) => await ExitAsync());
        startupItem.Click += (_, _) => ToggleStartup();
        menu.Opening += (_, _) =>
        {
            RefreshStartup();
            foreach (ToolStripMenuItem item in brightnessItem.DropDownItems)
                item.Checked = item.Tag is int brightness && brightness == light.GreenBrightness;
        };

        tray = new NotifyIcon
        {
            Icon = errorIcon,
            Text = "Camera Warning Light: checking",
            ContextMenuStrip = menu,
            Visible = true
        };

        desktop.Changed += DesktopChanged;
        timer.Tick += async (_, _) => await CheckAsync();
        timer.Start();
        _ = CheckAsync();
    }

    private async Task CheckAsync()
    {
        if (closing || pending is not null) return;

        pending = Task.Run(() => reporter.Check(() => desktop.IsAway));
        try
        {
            var status = await pending;
            if (closing) return;

            cameraItem.Text = status.CameraError is null
                ? status.Camera
                : $"Camera error: {status.CameraError}";
            lightItem.Text = status.LightError is null
                ? $"Light command sent: {status.Light.ToString().ToLowerInvariant()}"
                : $"Light error: {status.LightError}";
            desktopItem.Text = desktop.Error is { } desktopError
                ? desktopError
                : desktop.IsAway ? "Session locked or display off" : "Session available";

            var warning = status.CameraError ?? status.LightError ?? desktop.Error ?? settingsError;
            tray.Icon = warning is not null ? errorIcon
                : status.CameraActive == true ? activeIcon : status.Light == LightColour.Off ? awayIcon : idleIcon;
            var tip = warning is not null ? "Camera Warning Light: error"
                : status.CameraActive == true ? "Camera Warning Light: camera in use"
                    : status.Light == LightColour.Off ? "Camera Warning Light: away" : "Camera Warning Light: camera off";
            tray.Text = tip;

            if (warning is not null && warning != lastWarning)
            {
                tray.ShowBalloonTip(5000, "Camera Warning Light", warning, ToolTipIcon.Warning);
            }
            lastWarning = warning;
        }
        catch (Exception ex)
        {
            if (!closing)
            {
                cameraItem.Text = $"Monitoring error: {ex.Message}";
                lightItem.Text = "Light state unknown";
                tray.Icon = errorIcon;
                tray.Text = "Camera Warning Light: error";
                if (ex.Message != lastWarning)
                {
                    tray.ShowBalloonTip(5000, "Camera Warning Light", $"Monitoring failed: {ex.Message}", ToolTipIcon.Error);
                }
                lastWarning = ex.Message;
            }
        }
        finally
        {
            pending = null;
            if (recheckRequested && !closing)
            {
                recheckRequested = false;
                _ = CheckAsync();
            }
        }
    }

    private void DesktopChanged()
    {
        if (pending is not null) recheckRequested = true;
        else _ = CheckAsync();
    }

    private void SetGreenBrightness(int brightness)
    {
        try
        {
            GreenBrightnessSettings.Write(brightness);
            light.GreenBrightness = brightness;
            settingsError = null;
            DesktopChanged();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            MessageBox.Show($"Could not save green brightness: {ex.Message}", "Camera Warning Light", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RefreshStartup()
    {
        try
        {
            startupItem.Checked = StartupRegistration.IsEnabled();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            MessageBox.Show($"Could not read the startup setting: {ex.Message}", "Camera Warning Light", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ToggleStartup()
    {
        try
        {
            StartupRegistration.SetEnabled(!StartupRegistration.IsEnabled());
            RefreshStartup();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException)
        {
            MessageBox.Show($"Could not change the startup setting: {ex.Message}", "Camera Warning Light", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private async Task ExitAsync()
    {
        if (closing) return;
        closing = true;
        timer.Stop();
        if (pending is not null)
        {
            try { await pending; }
            catch (Exception ex)
            {
                MessageBox.Show($"Monitoring failed while exiting: {ex.Message}", "Camera Warning Light", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
        ExitThread();
    }

    protected override void ExitThreadCore()
    {
        timer.Dispose();
        desktop.Dispose();
        tray.Visible = false;
        tray.Dispose();
        menu.Dispose();
        idleIcon.Dispose();
        activeIcon.Dispose();
        errorIcon.Dispose();
        awayIcon.Dispose();
        base.ExitThreadCore();
    }

    private static Icon MakeIcon(Color colour)
    {
        using var bitmap = new Bitmap(32, 32);
        using (var graphics = Graphics.FromImage(bitmap))
        using (var brush = new SolidBrush(colour))
        using (var border = new Pen(Color.White, 2))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.FillEllipse(brush, 2, 2, 28, 28);
            graphics.DrawEllipse(border, 2, 2, 28, 28);
        }
        var handle = bitmap.GetHicon();
        try
        {
            using var icon = Icon.FromHandle(handle);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr handle);
}
