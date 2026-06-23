using HorizonCenterDash.Presentation;
using HorizonCenterDash.Telemetry;

namespace HorizonCenterDash.Tests;

public sealed class OverlayStateTests
{
    [Fact]
    public void PushTelemetry_ClampsDisplayedRpmAndMakesOverlayVisible()
    {
        var clock = new FakeClock(DateTimeOffset.Parse("2026-06-22T10:00:00Z"));
        var state = new OverlayState(clock, TimeSpan.FromSeconds(1));

        state.PushTelemetry(new ForzaTelemetry(true, 8500, 900, 9000, 4, CarOrdinal: 5678));
        var snapshot = state.GetSnapshot();

        Assert.True(snapshot.IsVisible);
        Assert.Equal(8500, snapshot.TargetRpm);
        Assert.Equal("4", snapshot.GearText);
        Assert.Equal(5678, snapshot.CarOrdinal);

    }

    [Fact]
    public void GetSnapshot_HidesOverlayAfterTelemetryTimeout()
    {
        var clock = new FakeClock(DateTimeOffset.Parse("2026-06-22T10:00:00Z"));
        var state = new OverlayState(clock, TimeSpan.FromSeconds(1));
        state.PushTelemetry(new ForzaTelemetry(true, 7000, 800, 4000, 3));

        clock.UtcNow += TimeSpan.FromMilliseconds(1001);

        Assert.False(state.GetSnapshot().IsVisible);
    }

    [Fact]
    public void PushTelemetry_IgnoresPacketsWhenRaceIsOff()
    {
        var clock = new FakeClock(DateTimeOffset.Parse("2026-06-22T10:00:00Z"));
        var state = new OverlayState(clock, TimeSpan.FromSeconds(1));

        state.PushTelemetry(new ForzaTelemetry(false, 7000, 800, 4000, 3));

        Assert.False(state.GetSnapshot().IsVisible);
    }

    private sealed class FakeClock(DateTimeOffset utcNow) : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = utcNow;
    }
}

