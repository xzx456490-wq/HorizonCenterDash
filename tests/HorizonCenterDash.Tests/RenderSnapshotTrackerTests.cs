using HorizonCenterDash.Presentation;

namespace HorizonCenterDash.Tests;

public sealed class RenderSnapshotTrackerTests
{
    [Fact]
    public void ShouldRender_RendersInitialVisibleSnapshot()
    {
        var tracker = new RenderSnapshotTracker(5);

        Assert.True(tracker.ShouldRender(new OverlaySnapshot(true, 800, 10_000, "1")));
    }

    [Fact]
    public void ShouldRender_SkipsIdenticalAndTinyRpmChanges()
    {
        var tracker = new RenderSnapshotTracker(5);
        tracker.ShouldRender(new OverlaySnapshot(true, 800, 10_000, "1"));

        Assert.False(tracker.ShouldRender(new OverlaySnapshot(true, 800, 10_000, "1")));
        Assert.False(tracker.ShouldRender(new OverlaySnapshot(true, 804, 10_000, "1")));
    }

    [Theory]
    [InlineData(806, 10_000, "1")]
    [InlineData(800, 10_000, "2")]
    [InlineData(800, 9_000, "1")]
    public void ShouldRender_RendersMeaningfulTelemetryChanges(float rpm, float maximumRpm, string gear)
    {
        var tracker = new RenderSnapshotTracker(5);
        tracker.ShouldRender(new OverlaySnapshot(true, 800, 10_000, "1"));

        Assert.True(tracker.ShouldRender(new OverlaySnapshot(true, rpm, maximumRpm, gear)));
    }

    [Fact]
    public void ShouldRender_RendersVisibilityTransitions()
    {
        var tracker = new RenderSnapshotTracker(5);
        tracker.ShouldRender(new OverlaySnapshot(true, 800, 10_000, "1"));

        Assert.True(tracker.ShouldRender(new OverlaySnapshot(false, 800, 10_000, "1")));
        Assert.False(tracker.ShouldRender(new OverlaySnapshot(false, 800, 10_000, "1")));
    }
}