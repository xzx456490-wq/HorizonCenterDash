namespace HorizonCenterDash.Presentation;

public sealed class TachometerScale
{
    private TachometerScale(
        double engineMaximumRpm,
        int maximumRpm,
        double redZoneStartRpm,
        double redZoneEndRpm,
        IReadOnlyList<TachometerTick> majorTicks)
    {
        EngineMaximumRpm = engineMaximumRpm;
        MaximumRpm = maximumRpm;
        RedZoneStartRpm = redZoneStartRpm;
        RedZoneEndRpm = redZoneEndRpm;
        MajorTicks = majorTicks;
    }

    public double EngineMaximumRpm { get; }
    public int MaximumRpm { get; }
    public double RedZoneStartRpm { get; }
    public double RedZoneEndRpm { get; }
    public IReadOnlyList<TachometerTick> MajorTicks { get; }

    public static TachometerScale Create(float engineMaximumRpm, float calibratedRedZoneStartRpm = -1)
    {
        var safeMaximum = Math.Clamp(
            float.IsFinite(engineMaximumRpm) ? engineMaximumRpm : 1000f,
            500f,
            30_000f);
        var scaleMaximum = Math.Max(1000, (int)Math.Ceiling(safeMaximum / 1000d) * 1000);
        var redZoneStart = calibratedRedZoneStartRpm >= 0
            ? Math.Clamp(calibratedRedZoneStartRpm, 0, scaleMaximum - 100)
            : Math.Max(0, safeMaximum - 1000);
        var ticks = Enumerable.Range(0, scaleMaximum / 1000 + 1)
            .Select(value => new TachometerTick(value * 1000, value * 1000d / scaleMaximum))
            .ToArray();

        return new TachometerScale(
            safeMaximum,
            scaleMaximum,
            redZoneStart,
            scaleMaximum,
            ticks);
    }

    public double Normalize(float rpm)
    {
        var safeRpm = float.IsFinite(rpm) ? rpm : 0;
        return Math.Clamp(safeRpm / MaximumRpm, 0d, 1d);
    }

    public static string FormatGear(byte gear) => gear == 0 ? "R" : gear.ToString();
}

public readonly record struct TachometerTick(int Rpm, double Position)
{
    public string Label => (Rpm / 1000).ToString();
}