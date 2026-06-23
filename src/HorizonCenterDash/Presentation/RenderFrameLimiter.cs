namespace HorizonCenterDash.Presentation;

public sealed class RenderFrameLimiter
{
    private readonly float rpmThreshold;
    private float? lastRenderedRpm;
    private bool lastRenderedWasInRedZone;

    public RenderFrameLimiter(float rpmThreshold = 0)
    {
        this.rpmThreshold = Math.Max(0, rpmThreshold);
    }

    public void Reset()
    {
        lastRenderedRpm = null;
        lastRenderedWasInRedZone = false;
    }

    public bool ShouldRenderDynamicFrame(float rpm, float maximumRpm, float redZoneStartRpm, bool force)
    {
        var safeRpm = float.IsFinite(rpm) ? rpm : 0;
        var safeMaximum = Math.Max(1, float.IsFinite(maximumRpm) ? maximumRpm : 1);
        var pixelEquivalentThreshold = rpmThreshold;
        var isInRedZone = safeRpm >= redZoneStartRpm;

        if (lastRenderedRpm is not { } prior)
        {
            lastRenderedRpm = safeRpm;
            lastRenderedWasInRedZone = isInRedZone;
            return true;
        }

        var shouldRender = force ||
            Math.Abs(safeRpm - prior) >= pixelEquivalentThreshold ||
            isInRedZone != lastRenderedWasInRedZone;

        if (shouldRender)
        {
            lastRenderedRpm = safeRpm;
            lastRenderedWasInRedZone = isInRedZone;
        }

        return shouldRender;
    }
}