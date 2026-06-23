namespace HorizonCenterDash.Telemetry;

public readonly record struct ForzaTelemetry(
    bool IsRaceOn,
    float EngineMaxRpm,
    float EngineIdleRpm,
    float CurrentEngineRpm,
    byte Gear,
    int CarOrdinal = 0);