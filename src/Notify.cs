using System;
using System.ComponentModel;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace ResetCast;

internal sealed class Notify : IDisposable
{
    internal const string Source = "DATA: CODEX-RESET.COM";
    private readonly NotifyIcon tray;
    private readonly bool sound;
    private readonly Func<Notice, string, bool> screen;
    private DateTimeOffset soundUntil;
    private bool landed;

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);

    internal Notify(Icon icon, IniFile config, Func<Notice, string, bool> screen, Action open)
    {
        this.screen = screen;
        sound = config?.Enabled("Sound") ?? true;
        if (config?.Enabled("WindowsNotifications") == false) return;
        tray = new NotifyIcon { Text = "ResetCast", Icon = icon, Visible = true };
        tray.Click += delegate { open(); };
        tray.BalloonTipClicked += delegate { open(); };
        tray.BalloonTipShown += delegate
        {
            // 집중 모드 등으로 Windows가 표시하지 않거나 오래 지연한 알림은 연주하지 않습니다.
            if (DateTimeOffset.UtcNow > soundUntil) return;
            soundUntil = default;
            if (Allowed()) Chime.Play(landed);
        };
    }

    private static bool Allowed() => SHQueryUserNotificationState(out int state) == 0 && state == 5;

    internal bool Show(Notice type, string message)
    {
        bool visible = screen(type, message);
        bool chime = sound && type is Notice.Landed or Notice.Away or Notice.Watch or Notice.Change;
        if (tray == null)
        {
            if (visible && chime && Allowed()) Chime.Play(type is Notice.Landed or Notice.Away);
            return visible;
        }

        if (type <= Notice.Forecast) message += "\n" + Source;
        if (chime)
        {
            landed = type is Notice.Landed or Notice.Away;
            soundUntil = DateTimeOffset.UtcNow.AddSeconds(10);
        }
        try
        {
            tray.ShowBalloonTip(8000, "ResetCast", message, ToolTipIcon.None);
            return true;
        }
        catch (Win32Exception)
        {
            soundUntil = default;
            return visible;
        }
    }

    public void Dispose() => tray?.Dispose();
}
