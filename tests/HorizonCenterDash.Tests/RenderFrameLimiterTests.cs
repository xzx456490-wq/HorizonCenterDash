using HorizonCenterDash.Presentation;

namespace HorizonCenterDash.Tests;

public sealed class RenderFrameLimiterTests
{
    [Fact]
    public void ShouldRenderDynamicFrame_RendersFirstFrame()
    {
        var limiter = new RenderFrameLimiter();

        Assert.True(limiter.ShouldRenderDynamicFrame(800, 10_000, 8_000, force: false));
    }

    [Fact]
    public void ShouldRenderDynamicFrame_RendersSubPixelRpmMovementByDefault()
    {
        var limiter = new RenderFrameLimiter();
        limiter.ShouldRenderDynamicFrame(800, 10_000, 8_000, force: false);

        Assert.True(limiter.ShouldRenderDynamicFrame(801, 10_000, 8_000, force: false));
    }

    [Fact]
    public void ShouldRenderDynamicFrame_RendersWhenCrossingRedZone()
    {
        var limiter = new RenderFrameLimiter();
        limiter.ShouldRenderDynamicFrame(7_995, 10_000, 8_000, force: false);

        Assert.True(limiter.ShouldRenderDynamicFrame(8_004, 10_000, 8_000, force: false));
    }

    [Fact]
    public void ShouldRenderDynamicFrame_ForceOverridesThreshold()
    {
        var limiter = new RenderFrameLimiter(12);
        limiter.ShouldRenderDynamicFrame(800, 10_000, 8_000, force: false);

        Assert.True(limiter.ShouldRenderDynamicFrame(801, 10_000, 8_000, force: true));
    }

    [Fact]
    public void ShouldRenderDynamicFrame_CanSkipTinyMovementWhenThresholdIsConfigured()
    {
        var limiter = new RenderFrameLimiter(12);
        limiter.ShouldRenderDynamicFrame(800, 10_000, 8_000, force: false);

        Assert.False(limiter.ShouldRenderDynamicFrame(801, 10_000, 8_000, force: false));
    }
}