using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using FontFamily = System.Windows.Media.FontFamily;
using Pen = System.Windows.Media.Pen;
using Point = System.Windows.Point;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace HorizonCenterDash.Presentation;

public sealed class TachometerControl : FrameworkElement
{
    private static readonly Typeface ScaleTypeface = new(
        new FontFamily("Bahnschrift SemiCondensed"),
        FontStyles.Normal,
        FontWeights.Medium,
        FontStretches.SemiCondensed);
    private static readonly Typeface AccentTypeface = new(
        new FontFamily("Bahnschrift SemiCondensed"),
        FontStyles.Italic,
        FontWeights.SemiBold,
        FontStretches.SemiCondensed);

    private static readonly Brush ShadowBrush = Freeze(new SolidColorBrush(Color.FromArgb(80, 0, 0, 0)));
    private static readonly Brush TrackBrush = Freeze(new SolidColorBrush(Color.FromArgb(150, 224, 229, 234)));
    private static readonly Brush TickBrush = Freeze(new SolidColorBrush(Color.FromArgb(190, 239, 242, 245)));
    private static readonly Brush BrightBrush = Freeze(new SolidColorBrush(Color.FromArgb(250, 255, 255, 255)));
    private static readonly Brush RedBrush = Freeze(new SolidColorBrush(Color.FromRgb(255, 38, 82)));
    private static readonly Brush GearFillBrush = Freeze(new SolidColorBrush(Color.FromArgb(72, 8, 10, 14)));
    private static readonly Pen ShadowTrackPen = CreatePen(ShadowBrush, 7);
    private static readonly Pen TrackPen = CreatePen(TrackBrush, 2.2);
    private static readonly Pen ActiveTrackPen = CreatePen(BrightBrush, 3.2);
    private static readonly Pen RedTrackPen = CreatePen(RedBrush, 5);
    private static readonly Pen MinorTickPen = CreatePen(TickBrush, 1);
    private static readonly Pen MajorTickPen = CreatePen(TickBrush, 1.6);
    private static readonly Pen RedMinorTickPen = CreatePen(RedBrush, 1.2);
    private static readonly Pen RedMajorTickPen = CreatePen(RedBrush, 1.9);
    private static readonly Pen WhitePointerGlowPen = CreatePen(Freeze(new SolidColorBrush(Color.FromArgb(80, 255, 255, 255))), 8);
    private static readonly Pen RedPointerGlowPen = CreatePen(Freeze(new SolidColorBrush(Color.FromArgb(95, 255, 38, 82))), 8);
    private static readonly Pen WhitePointerPen = CreatePen(BrightBrush, 4.2);
    private static readonly Pen RedPointerPen = CreatePen(RedBrush, 4.2);
    private static readonly Pen GearShadowPen = CreatePen(ShadowBrush, 8);
    private static readonly Pen GearOuterPen = CreatePen(BrightBrush, 2.5);
    private static readonly Pen GearInnerPen = CreatePen(Freeze(new SolidColorBrush(Color.FromArgb(100, 255, 255, 255))), 1);

    private TachometerScale scale = TachometerScale.Create(10_000);
    private DrawingGroup? staticLayer;
    private double staticLayerWidth;
    private double staticLayerHeight;
    private double staticLayerPixelsPerDip;
    private int staticLayerMaximumRpm;
    private double staticLayerRedZoneStartRpm;
    private float rpm;
    private string gear = "1";
    private FormattedText? cachedRpmText;
    private int cachedRpmValue = -1;
    private FormattedText? cachedGearText;
    private string? cachedGearValue;

    public void Update(TachometerScale nextScale, float nextRpm, string nextGear)
    {
        if (scale.MaximumRpm != nextScale.MaximumRpm ||
            Math.Abs(scale.RedZoneStartRpm - nextScale.RedZoneStartRpm) > 1)
        {
            staticLayer = null;
        }

        scale = nextScale;
        rpm = nextRpm;
        gear = nextGear;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        if (ActualWidth < 300 || ActualHeight < 70)
        {
            return;
        }

        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        EnsureStaticLayer(pixelsPerDip);
        drawingContext.DrawDrawing(staticLayer);
        DrawDynamicLayer(drawingContext, pixelsPerDip);
    }

    private void EnsureStaticLayer(double pixelsPerDip)
    {
        if (staticLayer is not null &&
            Math.Abs(staticLayerWidth - ActualWidth) < 0.1 &&
            Math.Abs(staticLayerHeight - ActualHeight) < 0.1 &&
            Math.Abs(staticLayerPixelsPerDip - pixelsPerDip) < 0.01 &&
            staticLayerMaximumRpm == scale.MaximumRpm &&
            Math.Abs(staticLayerRedZoneStartRpm - scale.RedZoneStartRpm) < 1)
        {
            return;
        }

        staticLayerWidth = ActualWidth;
        staticLayerHeight = ActualHeight;
        staticLayerPixelsPerDip = pixelsPerDip;
        staticLayerMaximumRpm = scale.MaximumRpm;
        staticLayerRedZoneStartRpm = scale.RedZoneStartRpm;

        var layout = GetLayout();
        var layer = new DrawingGroup();
        using (var context = layer.Open())
        {
            context.DrawLine(ShadowTrackPen, new Point(layout.Left, layout.Baseline + 2), new Point(layout.Right, layout.Baseline + 2));
            context.DrawLine(TrackPen, new Point(layout.Left, layout.Baseline), new Point(layout.Right, layout.Baseline));
            context.DrawLine(RedTrackPen, new Point(layout.RedStartX, layout.Baseline), new Point(layout.Right, layout.Baseline));
            DrawTicksAndLabels(context, layout, pixelsPerDip);
            DrawStaticGear(context, layout);
        }

        layer.Freeze();
        staticLayer = layer;
    }

    private void DrawTicksAndLabels(DrawingContext context, TachometerLayout layout, double pixelsPerDip)
    {
        var minorStepCount = scale.MaximumRpm / 250;
        for (var index = 0; index <= minorStepCount; index++)
        {
            var rpmValue = index * 250;
            var x = layout.Left + layout.BarWidth * index / minorStepCount;
            var isMajor = index % 4 == 0;
            var isRed = rpmValue >= scale.RedZoneStartRpm;
            var tickHeight = isMajor ? 12 : 6;
            var pen = isRed
                ? isMajor ? RedMajorTickPen : RedMinorTickPen
                : isMajor ? MajorTickPen : MinorTickPen;
            context.DrawLine(pen, new Point(x, layout.Baseline + 7), new Point(x, layout.Baseline + 7 + tickHeight));
        }

        foreach (var tick in scale.MajorTicks)
        {
            var isRed = tick.Rpm >= scale.RedZoneStartRpm;
            var label = CreateText(tick.Label, isRed ? 16 : 15, isRed ? RedBrush : TickBrush, ScaleTypeface, pixelsPerDip);
            var x = layout.Left + layout.BarWidth * tick.Position - label.Width / 2;
            context.DrawText(label, new Point(x, layout.Baseline + 23));
        }
    }

    private static void DrawStaticGear(DrawingContext context, TachometerLayout layout)
    {
        var center = new Point(layout.GearLeft + layout.GearSize / 2, 43);
        var radius = layout.GearSize / 2;
        context.DrawEllipse(null, GearShadowPen, new Point(center.X + 1, center.Y + 2), radius, radius);
        context.DrawEllipse(GearFillBrush, GearOuterPen, center, radius, radius);
        context.DrawEllipse(null, GearInnerPen, center, radius - 5, radius - 5);
    }

    private void DrawDynamicLayer(DrawingContext context, double pixelsPerDip)
    {
        var layout = GetLayout();
        var pointerX = layout.Left + layout.BarWidth * scale.Normalize(rpm);
        var activeEndX = Math.Min(pointerX, layout.RedStartX);
        if (activeEndX > layout.Left)
        {
            context.DrawLine(ActiveTrackPen, new Point(layout.Left, layout.Baseline), new Point(activeEndX, layout.Baseline));
        }

        var isInRedZone = rpm >= scale.RedZoneStartRpm;
        var pointerGlowPen = isInRedZone ? RedPointerGlowPen : WhitePointerGlowPen;
        var pointerPen = isInRedZone ? RedPointerPen : WhitePointerPen;
        context.DrawLine(pointerGlowPen, new Point(pointerX - 4, layout.Baseline - 15), new Point(pointerX + 3, layout.Baseline + 2));
        context.DrawLine(pointerPen, new Point(pointerX - 4, layout.Baseline - 15), new Point(pointerX + 3, layout.Baseline + 2));

        var rpmText = GetRpmText(pixelsPerDip);
        context.DrawText(rpmText, new Point(layout.Right - rpmText.Width, 66));

        var gearText = GetGearText(pixelsPerDip);
        var gearCenterX = layout.GearLeft + layout.GearSize / 2;
        context.DrawText(gearText, new Point(gearCenterX - gearText.Width / 2, 43 - gearText.Height / 2 - 2));
    }

    private FormattedText GetRpmText(double pixelsPerDip)
    {
        var roundedRpm = Math.Max(0, (int)Math.Round(rpm / 10d) * 10);
        if (cachedRpmText is null || cachedRpmValue != roundedRpm)
        {
            cachedRpmValue = roundedRpm;
            cachedRpmText = CreateText($"{roundedRpm:N0}  RPM", 14, BrightBrush, AccentTypeface, pixelsPerDip);
        }

        return cachedRpmText;
    }

    private FormattedText GetGearText(double pixelsPerDip)
    {
        if (cachedGearText is null || !string.Equals(cachedGearValue, gear, StringComparison.Ordinal))
        {
            cachedGearValue = gear;
            cachedGearText = CreateText(gear, 35, BrightBrush, AccentTypeface, pixelsPerDip);
        }

        return cachedGearText;
    }

    private TachometerLayout GetLayout()
    {
        const double left = 18;
        const double gearSize = 62;
        const double gearGap = 28;
        const double baseline = 24;
        var gearLeft = ActualWidth - gearSize - 7;
        var right = gearLeft - gearGap;
        var barWidth = right - left;
        var redStartX = left + barWidth * (scale.RedZoneStartRpm / scale.MaximumRpm);
        return new TachometerLayout(left, right, barWidth, baseline, redStartX, gearLeft, gearSize);
    }

    private static FormattedText CreateText(string text, double size, Brush brush, Typeface typeface, double pixelsPerDip) =>
        new(text, CultureInfo.InvariantCulture, System.Windows.FlowDirection.LeftToRight, typeface, size, brush, pixelsPerDip);

    private static Pen CreatePen(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
        };
        pen.Freeze();
        return pen;
    }

    private static T Freeze<T>(T freezable) where T : Freezable
    {
        freezable.Freeze();
        return freezable;
    }

    private readonly record struct TachometerLayout(
        double Left,
        double Right,
        double BarWidth,
        double Baseline,
        double RedStartX,
        double GearLeft,
        double GearSize);
}