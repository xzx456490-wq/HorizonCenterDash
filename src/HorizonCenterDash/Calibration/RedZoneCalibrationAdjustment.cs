namespace HorizonCenterDash.Calibration;

public static class RedZoneCalibrationAdjustment
{
    public static float Apply(float redZoneStartRpm, float displayMaximumRpm, int offsetRpm)
    {
        var safeMaximum = Math.Clamp(float.IsFinite(displayMaximumRpm) ? displayMaximumRpm : 1000f, 1000f, 30_000f);
        var adjusted = (float)(RedZoneArcDetector.RoundCalibrationRpm(redZoneStartRpm + offsetRpm));
        return Math.Clamp(adjusted, safeMaximum * 0.5f, safeMaximum * 0.98f);
    }
}