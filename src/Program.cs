using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using ResetCast.Sources;

namespace ResetCast;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--selftest")
            return SelfTest.Run();

        using var instance = new Mutex(false, @"Local\ResetCast", out bool first);
        if (!first)
            return 0;

        Settings settings = null;
        try { settings = new Settings(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or DecoderFallbackException)
        {
            // 설정을 읽을 수 없어도 메모리에서 공개 데이터를 갱신합니다.
        }
        using var personal = new PersonalSource(settings);
        using var site = new ResetSite(settings);
        using var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        using var window = new PersonalView(personal) { Icon = icon };
        site.Updated += personal.GlobalChanged;
        window.Shown += delegate { personal.Start(); site.Start(); };
        Application.Run(window);
        return 0;
    }
}
