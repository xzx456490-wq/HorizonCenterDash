using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using HorizonCenterDash.Calibration;
using HorizonCenterDash.Configuration;
using HorizonCenterDash.Presentation;
using HorizonCenterDash.Telemetry;

namespace HorizonCenterDash;

public partial class MainWindow : Window
{
    private const int GwlExStyle = -20;
    private const int WsExTransparent = 0x00000020;
    private const int WsExToolWindow = 0x00000080;
    private const int WsExNoActivate = 0x08000000;

    private readonly AppSettings settings;
    private readonly RedZoneProfileStore profileStore;
    private readonly OverlayState overlayState;
    private readonly Stopwatch frameClock = Stopwatch.StartNew();
    private readonly Stopwatch demoClock = Stopwatch.StartNew();
    private readonly RenderSnapshotTracker renderTracker = new(5);
    private readonly RenderFrameLimiter frameLimiter = new();
    private readonly DispatcherTimer idleTimer;
    private TachometerScale scale;
    private double lastFrameSeconds;
    private float displayedRpm;
    private int lastCarOrdinal;
    private bool manuallyHidden;
    private bool overlayVisible;
    private bool renderingActive;

    public MainWindow(AppSettings settings, OverlayState overlayState, RedZoneProfileStore profileStore, bool demoMode, bool previewMode)
    {
        InitializeComponent();
        this.settings = settings;
        this.profileStore = profileStore;
        this.overlayState = overlayState;
        DemoMode = demoMode;
        PreviewMode = previewMode;

        if (previewMode)
        {
            ShowInTaskbar = true;
            ShowActivated = true;
            Focusable = true;
            Topmost = false;
            Background = new SolidColorBrush(System.Windows.Media.Color.FromRgb(20, 23, 28));
        }

        scale = TachometerScale.Create(10_000);
        Width = settings.Width;
        Height = 100;
        idleTimer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(50),
        };
        idleTimer.Tick += OnIdleTick;

        Loaded += OnLoaded;
        SourceInitialized += OnSourceInitialized;
        Closed += OnClosed;
    }

    public bool DemoMode { get; }

    public bool PreviewMode { get; }

    public void ToggleManualVisibility() => manuallyHidden = !manuallyHidden;

    public void RefreshScale() => lastCarOrdinal = int.MinValue;

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        Left = (SystemParameters.PrimaryScreenWidth - Width) / 2;
        Top = SystemParameters.PrimaryScreenHeight - Height - settings.BottomMargin;
        idleTimer.Start();
        SetRenderingActive(true);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        if (PreviewMode)
        {
            return;
        }

        var handle = new WindowInteropHelper(this).Handle;
        var extendedStyle = GetWindowLongPtr(handle, GwlExStyle).ToInt64();
        SetWindowLongPtr(handle, GwlExStyle, new IntPtr(extendedStyle | WsExTransparent | WsExToolWindow | WsExNoActivate));
    }

    private void OnIdleTick(object? sender, EventArgs e)
    {
        if (!renderingActive)
        {
            RenderFrame();
        }
    }

    private void OnRenderingFrame(object? sender, EventArgs e) => RenderFrame();

    private void RenderFrame()
    {
        if (DemoMode)
        {
            PushDemoTelemetry();
        }

        var snapshot = overlayState.GetSnapshot();
        var shouldShow = snapshot.IsVisible && !manuallyHidden;
        var visibilityChanged = shouldShow != overlayVisible;
        if (visibilityChanged)
        {
            overlayVisible = shouldShow;
            Opacity = shouldShow ? settings.Opacity : 0;
            frameLimiter.Reset();
            SetRenderingActive(shouldShow);
        }

        var telemetryChanged = renderTracker.ShouldRender(snapshot);
        if (!shouldShow)
        {
            lastFrameSeconds = frameClock.Elapsed.TotalSeconds;
            return;
        }

        var engineChanged = Math.Abs(scale.EngineMaximumRpm - snapshot.MaximumRpm) > 1;
        var carChanged = snapshot.CarOrdinal != lastCarOrdinal;
        if (engineChanged || carChanged)
        {
            lastCarOrdinal = snapshot.CarOrdinal;
            var calibratedRedZone = snapshot.CarOrdinal > 0
                ? profileStore.GetOrDefault(snapshot.CarOrdinal, snapshot.MaximumRpm, -1f)
                : -1f;

            scale = TachometerScale.Create(snapshot.MaximumRpm, calibratedRedZone);
            frameLimiter.Reset();
        }

        var forceRender = visibilityChanged || telemetryChanged || engineChanged || carChanged;
        var isConverging = Math.Abs(snapshot.TargetRpm - displayedRpm) >= 1;
        if (!forceRender && !isConverging)
        {
            return;
        }

        var now = frameClock.Elapsed.TotalSeconds;
        var delta = Math.Clamp(now - lastFrameSeconds, 0, 0.1);
        lastFrameSeconds = now;
        var interpolation = 1 - Math.Exp(-delta / 0.035);
        displayedRpm += (snapshot.TargetRpm - displayedRpm) * (float)interpolation;

        if (!frameLimiter.ShouldRenderDynamicFrame(displayedRpm, scale.MaximumRpm, (float)scale.RedZoneStartRpm, forceRender))
        {
            return;
        }

        Tachometer.Update(scale, displayedRpm, snapshot.GearText);
    }

    private void SetRenderingActive(bool active)
    {
        if (renderingActive == active)
        {
            return;
        }

        renderingActive = active;
        if (active)
        {
            CompositionTarget.Rendering += OnRenderingFrame;
        }
        else
        {
            CompositionTarget.Rendering -= OnRenderingFrame;
        }
    }

    private void PushDemoTelemetry()
    {
        const float maximumRpm = 9_200;
        var cycle = demoClock.Elapsed.TotalSeconds % 5;
        var ratio = cycle < 4.5 ? 0.08 + cycle / 4.5 * 0.92 : 0.08;
        var rpm = (float)(maximumRpm * ratio);
        var gear = (byte)Math.Clamp((int)(ratio * 6) + 1, 1, 6);
        overlayState.PushTelemetry(new ForzaTelemetry(true, maximumRpm, 900, rpm, gear));
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        SetRenderingActive(false);
        idleTimer.Stop();
        idleTimer.Tick -= OnIdleTick;
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    private static extern IntPtr GetWindowLongPtr(IntPtr windowHandle, int index);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr(IntPtr windowHandle, int index, IntPtr newLong);
}