using System.Drawing;
using HorizonCenterDash.Calibration;

namespace HorizonCenterDash.Tests;

public sealed class RealScreenshotCalibrationTests
{
    [Fact]
    public void TryDetect_RecognizesUsers1920By1080HudScreenshot()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "vehicle-red-zone.jpg");
        using var fullScreen = new Bitmap(path);
        using var hud = fullScreen.Clone(
            new Rectangle(fullScreen.Width - 520, fullScreen.Height - 540, 520, 520),
            fullScreen.PixelFormat);

        var detected = RedZoneArcDetector.TryDetect(hud, 10_000, out var redZoneStart);

        Assert.True(detected);
        Assert.InRange(redZoneStart, 7_500, 7_900);
    }

    [Fact]
    public void TryDetect_RecognizesCurrentHudRedZoneBodyStart()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "current-hud-red-zone.png");
        using var hud = new Bitmap(path);

        var detected = RedZoneArcDetector.TryDetect(hud, 10_000, out var redZoneStart);

        Assert.True(detected);
        Assert.InRange(redZoneStart, 7_900, 8_100);
    }
}