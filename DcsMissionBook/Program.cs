using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DcsMissionBook;

internal static class Program
{
    // 2026-12-10: one copy only -- a second start (StartDCS or the shortcut) brings the running one to the front
    private const string MutexName = "GreenFlashSoftware.DcsMissionBook";

    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, MutexName, out bool first);
        if( !first ) { ShowRunning(); return; }
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }

    /// <summary>Restores and activates the window of the copy already running.</summary>
    private static void ShowRunning()
    {
        using var me = Process.GetCurrentProcess();
        foreach( var p in Process.GetProcessesByName(me.ProcessName) )
        {
            using( p )
            {
                if( p.Id == me.Id || p.MainWindowHandle == IntPtr.Zero ) continue;
                if( IsIconic(p.MainWindowHandle) ) ShowWindow(p.MainWindowHandle, SW_RESTORE);
                SetForegroundWindow(p.MainWindowHandle);
                return;
            }
        }
    }

    private const int SW_RESTORE = 9;
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hWnd);
}
