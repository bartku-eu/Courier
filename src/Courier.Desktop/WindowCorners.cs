using System.Runtime.InteropServices;
using Avalonia.Controls;
namespace Courier;
// Disables Windows 11 DWM rounding without replacing the native window frame,
// so drag, resize, snap, shadow and maximize/restore keep working.
internal static class WindowCorners
{
    const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    const int DWMWCP_DONOTROUND = 1;
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
    public static void Apply(Window window)
    {
        if(!OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))return;
        var handle=window.TryGetPlatformHandle();
        if(handle==null||handle.Handle==IntPtr.Zero)return;
        try{var preference=DWMWCP_DONOTROUND;DwmSetWindowAttribute(handle.Handle,DWMWA_WINDOW_CORNER_PREFERENCE,ref preference,sizeof(int));}
        catch(Exception){/* DWM attributes are best-effort; keep the native frame intact. */}
    }
}
