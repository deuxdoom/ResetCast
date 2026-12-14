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
    private static int Main()
    {
        var args = Environment.GetCommandLineArgs();
        if (args.Length == 2 && args[1] == "--selftest")
            return SelfTest.Run();

        // 인계 중인 두 프로세스가 같은 뮤텍스를 유지해 일반 실행이 끼어들지 않게 합니다.
        EventWaitHandle ready = null;
        int pid = 0;
        if (args.Length == 3 && args[1] == "--updated" &&
            (!int.TryParse(args[2], out pid) || pid <= 0 ||
             !EventWaitHandle.TryOpenExisting(Updates.Release.Signal + pid, out ready))) return 1;
        using var instance = new Mutex(false, @"Local\ResetCast", out bool first);
        if (!first && ready == null)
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
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException
                                  or System.Security.SecurityException)
        {
            MessageBox.Show(Voice.Pick(
                "설정이나 상태 파일을 열 수 없어 기본값으로 실행합니다. 실행 폴더의 쓰기 권한과 ResetCast.ini의 UTF-8 인코딩을 확인하세요.",
                "Settings or state unavailable. Using defaults. Check write access beside the app and save ResetCast.ini as UTF-8."),
                "ResetCast", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        using var site = new ResetSite(settings);
        using var personal = new PersonalSource(settings, () => site.Now);
        using var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        using var window = new Tv.TvWindow(personal, site, settings, icon);
        window.HandleCreated += delegate { SetProp(window.Handle, Tag, (IntPtr)1); };
        window.Shown += delegate
        {
            // OnShown에서 실제 위젯의 첫 렌더링을 마친 뒤에만 교체를 확정합니다.
            if (ready != null)
            {
                if (!window.Presented || !Updates.Release.Arrive(pid, ready)) { window.Close(); return; }
                window.Updated();
            }
            personal.Start();
            site.Start();
        };
        Application.Run(window);
        return 0;
    }
}
