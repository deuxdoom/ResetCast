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
    private readonly Icon original;
    private Icon dotted;
    private int color;
    internal bool Sound { get; set; }
    internal bool Windows { get; set; }
    internal ContextMenuStrip Menu { set => tray.ContextMenuStrip = value; }
    private readonly Func<Notice, bool> screen;
    private DateTimeOffset soundUntil;
    private bool landed;
    private readonly Phone phone;

    [DllImport("shell32.dll")]
    private static extern int SHQueryUserNotificationState(out int state);

    internal Notify(Icon icon, IniFile config, Func<Notice, bool> screen, Action open)
    {
        this.screen = screen;
        if (string.Equals(config?["Ntfy"], "true", StringComparison.OrdinalIgnoreCase) &&
            Phone.Valid(config["NtfyTopic"])) phone = new Phone(config["NtfyTopic"]);
        Sound = config?.Enabled("Sound") ?? true;
        Windows = config?.Enabled("WindowsNotifications") ?? true;
        original = icon;
        tray = new NotifyIcon { Text = "ResetCast", Icon = icon, Visible = true };
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) open(); };
        tray.BalloonTipClicked += delegate { open(); };
        tray.BalloonTipShown += delegate
        {
            // 집중 모드 등으로 Windows가 표시하지 않거나 오래 지연한 알림은 연주하지 않습니다.
            if (DateTimeOffset.UtcNow > soundUntil) return;
            soundUntil = default;
            if (Sound && Allowed()) Chime.Play(landed);
        };
    }

    private static bool Allowed() => SHQueryUserNotificationState(out int state) == 0 && state == 5;

    internal bool Show(Notice type, string message)
    {
        bool displayed = screen(type);
        bool forwarded = phone?.Publish(type, message) == true;
        bool chime = Sound && type is Notice.Landed or Notice.Away or Notice.Watch or Notice.Change;
        if (!Windows)
        {
            if (displayed && chime && Allowed()) Chime.Play(type is Notice.Landed or Notice.Away);
            return displayed || forwarded;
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
            return displayed || forwarded;
        }
    }

    [DllImport("user32")] private static extern bool DestroyIcon(IntPtr icon);

    internal void Dot(int rgb, bool pending)
    {
        tray.Text = pending ? Voice.Pick("ResetCast · 새 알림", "ResetCast · New alert") : "ResetCast";
        if (color == rgb) return;
        using var image = new Bitmap(16, 16);
        using (var canvas = Graphics.FromImage(image))
        using (var brush = new SolidBrush(Color.FromArgb(0xff << 24 | rgb)))
        {
            canvas.DrawIcon(original, new Rectangle(0, 0, 16, 16));
            canvas.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            canvas.FillEllipse(Brushes.Black, 8, 8, 7, 7);
            canvas.FillEllipse(brush, 9, 9, 5, 5);
        }
        var handle = image.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(handle);
            var copy = (Icon)temp.Clone();
            tray.Icon = copy;
            dotted?.Dispose();
            dotted = copy;
            color = rgb;
        }
        finally { DestroyIcon(handle); }
    }

    public void Dispose()
    {
        phone?.Dispose();
        tray.Dispose();
        dotted?.Dispose();
    }
}
