using System.Drawing;
using System.Drawing.Imaging;
using Forms = System.Windows.Forms;

namespace HorizonCenterDash.Calibration;

public sealed class ScreenRedZoneCalibrationService
{
    internal const int CaptureWidth = 520;
    internal const int CaptureHeight = 520;
    internal const int BottomOffset = 20;

    public bool TryCalibrate(float engineMaximumRpm, out float redZoneStartRpm, string? debugCapturePath = null)
    {
        redZoneStartRpm = 0;
        var screen = Forms.Screen.PrimaryScreen;
        if (screen is null || screen.Bounds.Width < CaptureWidth || screen.Bounds.Height < CaptureHeight + BottomOffset)
        {
            return false;
        }

        var bounds = screen.Bounds;
        var captureX = bounds.Right - CaptureWidth;
        var captureY = bounds.Bottom - CaptureHeight - BottomOffset;
        using var screenshot = new Bitmap(CaptureWidth, CaptureHeight);
        using var graphics = Graphics.FromImage(screenshot);
        graphics.CopyFromScreen(captureX, captureY, 0, 0, screenshot.Size, CopyPixelOperation.SourceCopy);

        if (!string.IsNullOrWhiteSpace(debugCapturePath))
        {
            screenshot.Save(debugCapturePath, ImageFormat.Png);
        }

        var displayMaximumRpm = TachometerDisplayMaximum(engineMaximumRpm);
        return RedZoneArcDetector.TryDetect(screenshot, displayMaximumRpm, out redZoneStartRpm) &&
            RedZoneArcDetector.IsPlausible(redZoneStartRpm, displayMaximumRpm);
    }

    internal static int TachometerDisplayMaximum(float engineMaximumRpm)
    {
        var safeMaximum = Math.Clamp(float.IsFinite(engineMaximumRpm) ? engineMaximumRpm : 1000f, 500f, 30_000f);
        return Math.Max(1000, (int)Math.Ceiling(safeMaximum / 1000d) * 1000);
    }
}