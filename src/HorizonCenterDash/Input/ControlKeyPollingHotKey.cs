using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace HorizonCenterDash.Input;

public sealed class ControlKeyPollingHotKey : IDisposable
{
    private const int VkLeftControl = 0xA2;
    private const int VkRightControl = 0xA3;
    private const short KeyDownMask = unchecked((short)0x8000);

    private readonly ControlKeyReleaseDetector detector = new();
    private readonly DispatcherTimer timer;

    public ControlKeyPollingHotKey(Dispatcher dispatcher, TimeSpan interval)
    {
        timer = new DispatcherTimer(DispatcherPriority.Input, dispatcher)
        {
            Interval = interval,
        };
        timer.Tick += OnTick;
        timer.Start();
    }

    public event EventHandler? Pressed;

    public void Dispose()
    {
        timer.Stop();
        timer.Tick -= OnTick;
        GC.SuppressFinalize(this);
    }

    private static bool IsKeyDown(int virtualKey) =>
        (GetAsyncKeyState(virtualKey) & KeyDownMask) != 0;

    private void OnTick(object? sender, EventArgs e)
    {
        if (detector.Update(IsKeyDown(VkLeftControl), IsKeyDown(VkRightControl)))
        {
            Pressed?.Invoke(this, EventArgs.Empty);
        }
    }

    [DllImport("user32.dll")]
    private static extern short GetAsyncKeyState(int virtualKey);
}