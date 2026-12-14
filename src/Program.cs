using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using ResetCast.Sources;

namespace ResetCast;

internal static class Program
{
    private const string Tag = "ResetCast.Widget.1";
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern IntPtr FindWindowEx(IntPtr parent,
        IntPtr previous, string type, string title);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern IntPtr GetProp(IntPtr hwnd, string key);
    [DllImport("user32", CharSet = CharSet.Unicode)] private static extern bool SetProp(IntPtr hwnd, string key, IntPtr data);
    [DllImport("user32")] private static extern bool SetWindowPos(IntPtr hwnd, IntPtr after, int x, int y, int w, int h, int flags);
    [DllImport("user32")] private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32")] private static extern bool ShowWindowAsync(IntPtr hwnd, int cmd);

    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--selftest")
            return SelfTest.Run();

        using var instance = new Mutex(false, @"Local\ResetCast", out bool first);
        if (!first)
        {
            for (int i = 0; i < 20; i++)
            {
                var hwnd = IntPtr.Zero;
                while ((hwnd = FindWindowEx(IntPtr.Zero, hwnd, null, "ResetCast")) != IntPtr.Zero)
                {
                    if (GetProp(hwnd, Tag) == IntPtr.Zero) continue;
                    ShowWindowAsync(hwnd, 9);
                    SetWindowPos(hwnd, IntPtr.Zero, 0, 0, 0, 0, 0x4003); // ASYNCWINDOWPOS | NOMOVE | NOSIZE
                    SetForegroundWindow(hwnd);
                    return 0;
                }
                Thread.Sleep(50);
            }
            return 0;
        }

        Settings settings = null;
        try { settings = new Settings(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            // 설정을 읽을 수 없어도 메모리에서 공개 데이터를 갱신합니다.
        }
        using var site = new ResetSite(settings);
        using var personal = new PersonalSource(settings, () => site.Now);
        using var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        using var window = new Tv.TvWindow(personal, site, settings, icon);
        window.HandleCreated += delegate { SetProp(window.Handle, Tag, (IntPtr)1); };
        window.Shown += delegate { personal.Start(); site.Start(); };
        Application.Run(window);
        return 0;
    }
}
