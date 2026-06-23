using HorizonCenterDash.Input;

namespace HorizonCenterDash.Tests;

public sealed class RightControlHotKeyTests
{
    [Theory]
    [InlineData(0x0101, 0xA2, true)]
    [InlineData(0x0105, 0xA2, true)]
    [InlineData(0x0101, 0xA3, true)]
    [InlineData(0x0105, 0xA3, true)]
    [InlineData(0x0100, 0xA3, false)]
    [InlineData(0x0101, 0x43, false)]
    public void IsCalibrationTrigger_AcceptsControlRelease(int message, int virtualKey, bool expected)
    {
        Assert.Equal(expected, RightControlHotKey.IsCalibrationTrigger(message, virtualKey));
    }
}