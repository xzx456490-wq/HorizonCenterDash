using System.IO;
using System.Net.Sockets;
using HorizonCenterDash.Calibration;
using HorizonCenterDash.Configuration;
using HorizonCenterDash.Input;
using HorizonCenterDash.Presentation;
using HorizonCenterDash.Telemetry;
using Forms = System.Windows.Forms;

namespace HorizonCenterDash;

public partial class App : System.Windows.Application
{
    private readonly CancellationTokenSource shutdown = new();
    private readonly ScreenRedZoneCalibrationService calibrationService = new();
    private AppSettings settings = null!;
    private OverlayState state = null!;
    private RedZoneProfileStore profileStore = null!;
    private Forms.NotifyIcon? trayIcon;
    private UdpTelemetryReceiver? receiver;
    private Task? receiverTask;
    private MainWindow? overlayWindow;
    private readonly object calibrationHotKeyGate = new();
    private readonly TimeSpan calibrationHotKeyDebounce = TimeSpan.FromMilliseconds(500);
    private RightControlHotKey? calibrationHotKey;
    private ControlKeyPollingHotKey? calibrationPollingHotKey;
    private DateTime lastCalibrationHotKeyUtc = DateTime.MinValue;
    private bool calibrationInProgress;

    protected override void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;

        var settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        settings = AppSettings.Load(settingsPath);
        var isPreviewMode = e.Args.Any(argument => argument.Equals("--preview", StringComparison.OrdinalIgnoreCase));
        var isDemoMode = settings.DemoMode || isPreviewMode || e.Args.Any(argument => argument.Equals("--demo", StringComparison.OrdinalIgnoreCase));

        profileStore = new RedZoneProfileStore(Path.Combine(AppContext.BaseDirectory, "profiles.json"));
        state = new OverlayState(new SystemClock(), TimeSpan.FromMilliseconds(settings.TelemetryTimeoutMs));
        overlayWindow = new MainWindow(settings, state, profileStore, isDemoMode, isPreviewMode);
        CreateTrayIcon();

        if (!isDemoMode)
        {
            try
            {
                receiver = new UdpTelemetryReceiver(settings.ListenAddress, settings.UdpPort);
                receiver.TelemetryReceived += (_, telemetry) => state.PushTelemetry(telemetry);
                receiverTask = receiver.RunAsync(shutdown.Token);
            }
            catch (SocketException exception)
            {
                Forms.MessageBox.Show(
                    $"无法监听 UDP 端口 {settings.UdpPort}。请关闭占用该端口的程序后重试。\n\n{exception.SocketErrorCode}",
                    "Horizon CenterDash",
                    Forms.MessageBoxButtons.OK,
                    Forms.MessageBoxIcon.Error);
                Shutdown();
                return;
            }
        }

        overlayWindow.Show();
        if (!isPreviewMode)
        {
            TryInstallCalibrationHotKey();
        }
    }

    private void TryInstallCalibrationHotKey()
    {
        var hookInstalled = false;
        try
        {
            calibrationHotKey = new RightControlHotKey();
            calibrationHotKey.Pressed += OnCalibrationHotKeyPressed;
            hookInstalled = true;
        }
        catch (InvalidOperationException exception)
        {
            ShowNotification("热键 hook 不可用", "已启用 Ctrl 轮询兜底。" + exception.Message, Forms.ToolTipIcon.Warning);
            LogCalibrationEvent("Keyboard hook unavailable: " + exception.Message);
        }

        calibrationPollingHotKey = new ControlKeyPollingHotKey(Dispatcher, TimeSpan.FromMilliseconds(25));
        calibrationPollingHotKey.Pressed += OnCalibrationHotKeyPressed;
        LogCalibrationEvent($"Calibration hotkey armed. Hook={hookInstalled}, Polling=True.");
    }

    private void OnCalibrationHotKeyPressed(object? sender, EventArgs e)
    {
        var now = DateTime.UtcNow;
        lock (calibrationHotKeyGate)
        {
            if (now - lastCalibrationHotKeyUtc < calibrationHotKeyDebounce)
            {
                return;
            }

            lastCalibrationHotKeyUtc = now;
        }

        LogCalibrationEvent("Ctrl calibration hotkey received.");
        Dispatcher.BeginInvoke(CalibrateCurrentVehicle);
    }

    private void CreateTrayIcon()
    {
        var menu = new Forms.ContextMenuStrip();
        menu.Items.Add("显示 / 隐藏", null, (_, _) => overlayWindow?.ToggleManualVisibility());
        menu.Items.Add("校准当前车辆（Ctrl）", null, (_, _) => CalibrateCurrentVehicle());
        menu.Items.Add("红区左移 100 RPM", null, (_, _) => NudgeCurrentVehicleRedZone(-100));
        menu.Items.Add("红区右移 100 RPM", null, (_, _) => NudgeCurrentVehicleRedZone(100));
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("退出", null, (_, _) => Shutdown());

        trayIcon = new Forms.NotifyIcon
        {
            Text = "Horizon CenterDash v5.0",
            Icon = System.Drawing.SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true,
        };
        trayIcon.DoubleClick += (_, _) => overlayWindow?.ToggleManualVisibility();
    }

    private void CalibrateCurrentVehicle()
    {
        if (calibrationInProgress)
        {
            return;
        }

        var snapshot = state.GetSnapshot();
        LogCalibrationEvent($"Calibration requested. Visible={snapshot.IsVisible}, CarOrdinal={snapshot.CarOrdinal}, MaxRpm={snapshot.MaximumRpm:F0}.");
        if (!snapshot.IsVisible || snapshot.CarOrdinal <= 0)
        {
            LogCalibrationEvent("Calibration rejected: no visible telemetry or car ordinal.");
            ShowNotification("无法校准", "没有有效车辆数据。请进入驾驶画面后再按Ctrl。", Forms.ToolTipIcon.Warning);
            return;
        }

        calibrationInProgress = true;
        var restoreOverlay = overlayWindow?.IsVisible == true;
        try
        {
            var debugCapturePath = Path.Combine(AppContext.BaseDirectory, "last-calibration-capture.png");
            if (restoreOverlay)
            {
                overlayWindow!.Hide();
                Dispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.Render);
                System.Threading.Thread.Sleep(80);
            }

            if (!calibrationService.TryCalibrate(snapshot.MaximumRpm, out var redZoneStart, debugCapturePath))
            {
                LogCalibrationEvent($"Calibration failed: red zone was not detected from the screenshot. Capture={debugCapturePath}");
                ShowNotification(
                    "未识别到红区",
                    "已保存 last-calibration-capture.png。请确认截图里能看到原版仪表红区。",
                    Forms.ToolTipIcon.Warning);
                return;
            }

            var displayMaximumRpm = ScreenRedZoneCalibrationService.TachometerDisplayMaximum(snapshot.MaximumRpm);
            redZoneStart = RedZoneCalibrationAdjustment.Apply(redZoneStart, displayMaximumRpm, settings.CalibrationOffsetRpm);
            profileStore.Save(snapshot.CarOrdinal, snapshot.MaximumRpm, redZoneStart);
            LogCalibrationEvent($"Calibration saved. CarOrdinal={snapshot.CarOrdinal}, MaxRpm={snapshot.MaximumRpm:F0}, RedZoneStart={redZoneStart:F0}, Offset={settings.CalibrationOffsetRpm}.");
            overlayWindow?.RefreshScale();
            ShowNotification(
                "校准成功",
                $"红区起点：{redZoneStart:N0} RPM。该车辆以后会自动应用。",
                Forms.ToolTipIcon.Info);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or System.Runtime.InteropServices.ExternalException)
        {
            LogCalibrationEvent("Calibration exception: " + exception.Message);
            ShowNotification("校准失败", exception.Message, Forms.ToolTipIcon.Error);
        }
        finally
        {
            if (restoreOverlay)
            {
                overlayWindow?.Show();
            }

            calibrationInProgress = false;
        }
    }


    private void NudgeCurrentVehicleRedZone(int deltaRpm)
    {
        var snapshot = state.GetSnapshot();
        if (!snapshot.IsVisible || snapshot.CarOrdinal <= 0)
        {
            ShowNotification("无法微调", "没有有效车辆数据。请进入驾驶画面后再微调。", Forms.ToolTipIcon.Warning);
            return;
        }

        var displayMaximumRpm = ScreenRedZoneCalibrationService.TachometerDisplayMaximum(snapshot.MaximumRpm);
        var fallback = Math.Max(0, displayMaximumRpm - 1000);
        var current = profileStore.GetOrDefault(snapshot.CarOrdinal, snapshot.MaximumRpm, fallback);
        var adjusted = RedZoneCalibrationAdjustment.Apply(current, displayMaximumRpm, deltaRpm);
        profileStore.Save(snapshot.CarOrdinal, snapshot.MaximumRpm, adjusted);
        overlayWindow?.RefreshScale();
        LogCalibrationEvent($"Calibration nudged. CarOrdinal={snapshot.CarOrdinal}, MaxRpm={snapshot.MaximumRpm:F0}, Delta={deltaRpm}, RedZoneStart={adjusted:F0}.");
        ShowNotification("红区已微调", $"当前红区起点：{adjusted:N0} RPM。", Forms.ToolTipIcon.Info);
    }
    private void ShowNotification(string title, string message, Forms.ToolTipIcon icon)
    {
        trayIcon?.ShowBalloonTip(5000, title, message, icon);
    }

    private static void LogCalibrationEvent(string message)
    {
        try
        {
            var logPath = Path.Combine(AppContext.BaseDirectory, "calibration.log");
            File.AppendAllText(logPath, $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} {message}{Environment.NewLine}");
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    protected override void OnExit(System.Windows.ExitEventArgs e)
    {
        shutdown.Cancel();
        if (calibrationHotKey is not null)
        {
            calibrationHotKey.Pressed -= OnCalibrationHotKeyPressed;
            calibrationHotKey.Dispose();
        }

        if (calibrationPollingHotKey is not null)
        {
            calibrationPollingHotKey.Pressed -= OnCalibrationHotKeyPressed;
            calibrationPollingHotKey.Dispose();
        }

        overlayWindow?.Close();
        trayIcon?.Dispose();
        receiver?.DisposeAsync().AsTask().GetAwaiter().GetResult();
        try
        {
            receiverTask?.GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
        }

        shutdown.Dispose();
        base.OnExit(e);
    }
}