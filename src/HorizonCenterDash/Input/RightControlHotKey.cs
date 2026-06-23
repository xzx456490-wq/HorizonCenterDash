using System.Diagnostics;
using System.Runtime.InteropServices;

namespace HorizonCenterDash.Input;

public sealed class RightControlHotKey : IDisposable
{
    private const int WhKeyboardLl = 13;
    private const int WmKeyUp = 0x0101;
    private const int WmSysKeyUp = 0x0105;
    private const int VkLeftControl = 0xA2;
    private const int VkRightControl = 0xA3;

    private readonly HookProcedure hookProcedure;
    private IntPtr hookHandle;

    public RightControlHotKey()
    {
        hookProcedure = HandleKeyboardEvent;
        using var process = Process.GetCurrentProcess();
        using var module = process.MainModule;
        var moduleHandle = GetModuleHandle(module?.ModuleName);
        hookHandle = SetWindowsHookEx(WhKeyboardLl, hookProcedure, moduleHandle, 0);
        if (hookHandle == IntPtr.Zero)
        {
            throw new InvalidOperationException("无法注册 Ctrl 校准热键。", new System.ComponentModel.Win32Exception());
        }
    }

    public event EventHandler? Pressed;

    public static bool IsCalibrationTrigger(int message, int virtualKey) =>
        message is WmKeyUp or WmSysKeyUp && virtualKey is VkLeftControl or VkRightControl;

    public void Dispose()
    {
        if (hookHandle == IntPtr.Zero)
        {
            return;
        }

        UnhookWindowsHookEx(hookHandle);
        hookHandle = IntPtr.Zero;
        GC.SuppressFinalize(this);
    }

    private IntPtr HandleKeyboardEvent(int code, IntPtr message, IntPtr data)
    {
        if (code >= 0)
        {
            var virtualKey = Marshal.ReadInt32(data);
            if (IsCalibrationTrigger(message.ToInt32(), virtualKey))
            {
                Pressed?.Invoke(this, EventArgs.Empty);
            }
        }

        return CallNextHookEx(hookHandle, code, message, data);
    }

    private delegate IntPtr HookProcedure(int code, IntPtr message, IntPtr data);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int hookId, HookProcedure callback, IntPtr module, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr GetModuleHandle(string? moduleName);
}