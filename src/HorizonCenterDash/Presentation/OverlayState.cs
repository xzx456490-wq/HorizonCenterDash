using HorizonCenterDash.Telemetry;

namespace HorizonCenterDash.Presentation;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}

public sealed class OverlayState
{
    private readonly object syncRoot = new();
    private readonly IClock clock;
    private readonly TimeSpan telemetryTimeout;
    private ForzaTelemetry latestTelemetry;
    private DateTimeOffset lastPacketAt = DateTimeOffset.MinValue;

    public OverlayState(IClock clock, TimeSpan telemetryTimeout)
    {
        this.clock = clock;
        this.telemetryTimeout = telemetryTimeout;
    }

    public void PushTelemetry(ForzaTelemetry telemetry)
    {
        lock (syncRoot)
        {
            latestTelemetry = telemetry;
            lastPacketAt = clock.UtcNow;
        }
    }

    public OverlaySnapshot GetSnapshot()
    {
        lock (syncRoot)
        {
            var hasFreshTelemetry = latestTelemetry.IsRaceOn && clock.UtcNow - lastPacketAt <= telemetryTimeout;
            var maximumRpm = Math.Clamp(latestTelemetry.EngineMaxRpm, 500f, 30_000f);
            var targetRpm = Math.Clamp(latestTelemetry.CurrentEngineRpm, 0, maximumRpm);

            return new OverlaySnapshot(
                hasFreshTelemetry,
                targetRpm,
                maximumRpm,
                TachometerScale.FormatGear(latestTelemetry.Gear),
                latestTelemetry.CarOrdinal);
        }
    }
}

public readonly record struct OverlaySnapshot(
    bool IsVisible,
    float TargetRpm,
    float MaximumRpm,
    string GearText,
    int CarOrdinal = 0);