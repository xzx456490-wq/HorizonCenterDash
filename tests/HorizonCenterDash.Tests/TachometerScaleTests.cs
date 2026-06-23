using HorizonCenterDash.Presentation;

namespace HorizonCenterDash.Tests;

public sealed class TachometerScaleTests
{
    [Theory]
    [InlineData(6500, 7000)]
    [InlineData(8500, 9000)]
    [InlineData(9200, 10000)]
    [InlineData(10000, 10000)]
    public void Create_RoundsScaleToNextThousand(float maxRpm, int expectedScaleMaximum)
    {
        var scale = TachometerScale.Create(maxRpm);

        Assert.Equal(expectedScaleMaximum, scale.MaximumRpm);
        Assert.Equal(expectedScaleMaximum / 1000 + 1, scale.MajorTicks.Count);
    }

    [Theory]
    [InlineData(8500, 7500, 9000)]
    [InlineData(9200, 8200, 10000)]
    [InlineData(9500, 8500, 10000)]
    [InlineData(10000, 9000, 10000)]
    public void Create_UsesVehicleLimiterForVariableRedZoneStart(
        float engineMaximumRpm,
        double expectedStart,
        double expectedEnd)
    {
        var scale = TachometerScale.Create(engineMaximumRpm);

        Assert.Equal(expectedStart, scale.RedZoneStartRpm, 1);
        Assert.Equal(expectedEnd, scale.RedZoneEndRpm, 1);
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(4250, 0.472)]
    [InlineData(8500, 0.944)]
    [InlineData(9000, 1)]
    public void Normalize_ClampsRpmToScaleRange(float rpm, double expected)
    {
        var scale = TachometerScale.Create(8500f);

        Assert.Equal(expected, scale.Normalize(rpm), 3);
    }

    [Theory]
    [InlineData(0, "R")]
    [InlineData(1, "1")]
    [InlineData(4, "4")]
    public void FormatGear_UsesFh6DisplayConvention(byte gear, string expected)
    {
        Assert.Equal(expected, TachometerScale.FormatGear(gear));
    }

    [Theory]
    [InlineData(8500, 7800)]
    [InlineData(9200, 8200)]
    [InlineData(10000, 7800)]
    public void Create_UsesCalibratedRedZoneWhenProvided(float engineMaximumRpm, float calibratedRedZone)
    {
        var scale = TachometerScale.Create(engineMaximumRpm, calibratedRedZone);

        Assert.Equal(calibratedRedZone, scale.RedZoneStartRpm, 1);
    }

    [Fact]
    public void Create_FallsBackToEngineMaxMinus1000WhenNoCalibration()
    {
        var scale = TachometerScale.Create(8500f, -1);

        Assert.Equal(7500, scale.RedZoneStartRpm, 1);
    }

    [Fact]
    public void Create_ClampsInvalidCalibrationBelowScaleEnd()
    {
        var scale = TachometerScale.Create(9200f, 50_000f);

        Assert.Equal(9900, scale.RedZoneStartRpm, 1);
    }
}