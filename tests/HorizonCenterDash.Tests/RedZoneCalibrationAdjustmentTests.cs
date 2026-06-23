using HorizonCenterDash.Calibration;

namespace HorizonCenterDash.Tests;

public sealed class RedZoneCalibrationAdjustmentTests
{
    [Theory]
    [InlineData(7500, 10000, 100, 7600)]
    [InlineData(7500, 10000, -100, 7400)]
    [InlineData(200, 10000, -1000, 5000)]
    [InlineData(9900, 10000, 1000, 9800)]
    public void Apply_OffsetsAndClampsToPlausibleRange(float value, float scaleMaximum, int offset, float expected)
    {
        Assert.Equal(expected, RedZoneCalibrationAdjustment.Apply(value, scaleMaximum, offset));
    }
}