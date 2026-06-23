using System.Drawing;
using HorizonCenterDash.Calibration;

namespace HorizonCenterDash.Tests;

public sealed class RedZoneArcDetectorTests
{
    [Theory]
    [InlineData(0.77, 7700)]
    [InlineData(0.85, 8500)]
    [InlineData(0.90, 9000)]
    public void TryDetect_MapsMagentaArcStartToRpm(double startFraction, float expectedRpm)
    {
        using var bitmap = new Bitmap(520, 520);
        PaintArc(bitmap, startFraction);

        var detected = RedZoneArcDetector.TryDetect(bitmap, 10_000, out var startRpm);

        Assert.True(detected);
        Assert.InRange(startRpm, expectedRpm - 150, expectedRpm + 150);
    }



    [Theory]
    [InlineData(7512, 7500)]
    [InlineData(7513, 7525)]
    [InlineData(7537, 7525)]
    [InlineData(7538, 7550)]
    public void RoundCalibrationRpm_UsesTwentyFiveRpmSteps(float rpm, float expected)
    {
        Assert.Equal(expected, RedZoneArcDetector.RoundCalibrationRpm(rpm));
    }
    [Fact]
    public void TryDetect_SearchesShiftedHudCenter()
    {
        using var bitmap = new Bitmap(520, 520);
        PaintArc(bitmap, 0.80, centerX: 220, centerY: 260, radius: 190, color: Color.FromArgb(230, 20, 95));

        var detected = RedZoneArcDetector.TryDetect(bitmap, 10_000, out var startRpm);

        Assert.True(detected);
        Assert.InRange(startRpm, 7_800, 8_200);
    }
    [Fact]
    public void TryDetect_RejectsImageWithoutSustainedMagentaArc()
    {
        using var bitmap = new Bitmap(520, 520);

        Assert.False(RedZoneArcDetector.TryDetect(bitmap, 10_000, out _));
    }


    [Theory]
    [InlineData(0, 10000, false)]
    [InlineData(4900, 10000, false)]
    [InlineData(7700, 10000, true)]
    [InlineData(9900, 10000, false)]
    public void IsPlausible_RejectsImpossibleCalibration(float redZoneStart, float scaleMaximum, bool expected)
    {
        Assert.Equal(expected, RedZoneArcDetector.IsPlausible(redZoneStart, scaleMaximum));
    }
    private static void PaintArc(Bitmap bitmap, double startFraction) =>
        PaintArc(bitmap, startFraction, centerX: 300, centerY: 300, radius: 220, color: Color.FromArgb(255, 25, 105));

    private static void PaintArc(Bitmap bitmap, double startFraction, int centerX, int centerY, int radius, Color color)
    {
        const double startAngle = -222;
        const double sweep = 222;
        for (var fraction = startFraction; fraction <= 1.02; fraction += 0.002)
        {
            var angle = (startAngle + sweep * fraction) * Math.PI / 180;
            var x = (int)Math.Round(centerX + radius * Math.Cos(angle));
            var y = (int)Math.Round(centerY + radius * Math.Sin(angle));
            for (var offsetX = -2; offsetX <= 2; offsetX++)
            {
                for (var offsetY = -2; offsetY <= 2; offsetY++)
                {
                    if (x + offsetX is >= 0 and < 520 && y + offsetY is >= 0 and < 520)
                    {
                        bitmap.SetPixel(x + offsetX, y + offsetY, color);
                    }
                }
            }
        }
    }
}