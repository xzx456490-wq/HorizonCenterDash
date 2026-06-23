namespace HorizonCenterDash.Input;

public sealed class ControlKeyReleaseDetector
{
    private bool wasControlDown;

    public bool Update(bool leftControlDown, bool rightControlDown)
    {
        var isControlDown = leftControlDown || rightControlDown;
        var released = wasControlDown && !isControlDown;
        wasControlDown = isControlDown;
        return released;
    }
}