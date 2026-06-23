namespace HorizonCenterDash.Presentation;

public sealed class RenderSnapshotTracker
{
    private readonly float rpmThreshold;
    private OverlaySnapshot? previous;

    public RenderSnapshotTracker(float rpmThreshold)
    {
        this.rpmThreshold = Math.Max(0, rpmThreshold);
    }

    public bool ShouldRender(OverlaySnapshot snapshot)
    {
        if (previous is not { } prior)
        {
            previous = snapshot;
            return snapshot.IsVisible;
        }

        var visibilityChanged = prior.IsVisible != snapshot.IsVisible;
        var telemetryChanged =
            Math.Abs(prior.TargetRpm - snapshot.TargetRpm) >= rpmThreshold ||
            Math.Abs(prior.MaximumRpm - snapshot.MaximumRpm) > 1 ||
            !string.Equals(prior.GearText, snapshot.GearText, StringComparison.Ordinal);
        var shouldRender = visibilityChanged || (snapshot.IsVisible && telemetryChanged);

        if (shouldRender)
        {
            previous = snapshot;
        }

        return shouldRender;
    }
}