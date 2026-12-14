using System;
using System.Drawing;
using System.Threading;
using System.Windows.Forms;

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

        using var icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        using var window = new Form
        {
            Text = "ResetCast",
            Icon = icon,
            ClientSize = new Size(240, 200)
        };
        Application.Run(window);
        return 0;
    }
}
