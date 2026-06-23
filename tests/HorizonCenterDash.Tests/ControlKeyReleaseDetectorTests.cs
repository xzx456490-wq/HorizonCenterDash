using HorizonCenterDash.Input;

namespace HorizonCenterDash.Tests;

public sealed class ControlKeyReleaseDetectorTests
{
    [Fact]
    public void Update_TriggersOnceWhenLeftControlIsReleased()
    {
        var detector = new ControlKeyReleaseDetector();

        Assert.False(detector.Update(leftControlDown: false, rightControlDown: false));
        Assert.False(detector.Update(leftControlDown: true, rightControlDown: false));
        Assert.False(detector.Update(leftControlDown: true, rightControlDown: false));
        Assert.True(detector.Update(leftControlDown: false, rightControlDown: false));
        Assert.False(detector.Update(leftControlDown: false, rightControlDown: false));
    }

    [Fact]
    public void Update_TriggersOnceWhenRightControlIsReleased()
    {
        var detector = new ControlKeyReleaseDetector();

        Assert.False(detector.Update(leftControlDown: false, rightControlDown: true));
        Assert.True(detector.Update(leftControlDown: false, rightControlDown: false));
    }

    [Fact]
    public void Update_DoesNotTriggerWhenOneControlKeyRemainsDown()
    {
        var detector = new ControlKeyReleaseDetector();

        Assert.False(detector.Update(leftControlDown: true, rightControlDown: true));
        Assert.False(detector.Update(leftControlDown: false, rightControlDown: true));
        Assert.True(detector.Update(leftControlDown: false, rightControlDown: false));
    }
}