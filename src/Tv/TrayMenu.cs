using System;
using System.Drawing;
using System.Windows.Forms;
using Microsoft.Win32;
using Monitor = System.Windows.Forms.Screen;
using static ResetCast.Voice;

namespace ResetCast.Tv;

// 화면에 나타나기 전에 위치를 제한합니다. 옆 모니터로 먼저 넘어가면 DPI 변경으로 메뉴가 닫힐 수 있습니다.
internal sealed class WidgetMenu : ContextMenuStrip
{
    protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
    {
        var area = (SourceControl is Control owner ? Monitor.FromControl(owner) : Monitor.FromPoint(Cursor.Position)).WorkingArea;
        var at = Fit(new Rectangle(x, y, width, height), area);
        base.SetBoundsCore(at.X, at.Y, width, height, specified);
    }

    internal static Point Fit(Rectangle menu, Rectangle area) => new Point(
        Math.Max(area.Left, Math.Min(menu.Left, area.Right - menu.Width)),
        Math.Max(area.Top, Math.Min(menu.Top, area.Bottom - menu.Height)));

    protected override void OnOpened(EventArgs e)
    {
        var area = Monitor.FromControl(this).WorkingArea;
        DefaultDropDownDirection = Left - area.Left > area.Right - Right
            ? ToolStripDropDownDirection.Left : ToolStripDropDownDirection.Right;
        base.OnOpened(e);
    }
}

internal sealed partial class TvWindow
{
    private readonly WidgetMenu menu = new WidgetMenu();

    private void ConfigureMenu()
    {
        menu.Renderer = new MenuSkin(menu, Icon);
        var root = menu.Items;
        var title = root.Entry("RESETCAST");
        title.Enabled = false;
        title.Padding = new Padding(0, 8, 0, 8);

        void Item(ToolStripItemCollection parent, string name, Action action, Func<bool> check = null, MenuGlyph? glyph = null)
        {
            var entry = parent.Entry(name, (_, __) => action(), glyph);
            if (check != null) menu.Opening += delegate { entry.Checked = check(); };
        }
        void Store(string key, object value)
        {
            if (settings != null)
            {
                settings.Config[key] = value.ToString();
                Save(settings.Config);
            }
            Render(true);
        }
        root.Entry(Pick("새로고침", "Refresh"), (_, __) => RefreshData(), MenuGlyph.Refresh).ShortcutKeyDisplayString = "F5";
        var visibility = root.Entry("", (_, __) => { if (InTray) Open(); else Hide(); });
        menu.Opening += delegate
        {
            visibility.Text = InTray ? Pick("위젯 표시", "Show widget") : Pick("트레이로 숨기기", "Hide to tray");
            visibility.Tag = InTray ? MenuGlyph.Show : MenuGlyph.Hide;
        };
        root.Add("-");
        var sizes = root.Entry(Pick("크기", "Size"), glyph: MenuGlyph.Size).DropDownItems;
        foreach (int n in new[] { 75, 100, 150 })
            Item(sizes, n + "%", () =>
            {
                percent = n;
                SetScale(dpi);
                Reposition(Monitor.FromHandle(Handle));
                if (!defaultCorner) Remember();
                Store("Size", n);
            }, () => percent == n);
        Item(root, Pick("항상 위", "Always on top"),
            () => Store("TopMost", TopMost = !TopMost), () => TopMost, MenuGlyph.Pin);
        Item(root, Pick("펫 모드", "Pet mode"), () =>
        {
            page = 0;
            cycle.Reset();
            petMode = !petMode;
            if (!petMode) renderer?.ReleasePet();
            Store("PetMode", petMode);
        }, () => petMode, MenuGlyph.Pet);
        Item(root, Pick("효과음", "Sound"),
            () => Store("Sound", notify.Sound = !notify.Sound), () => notify.Sound, MenuGlyph.Sound);
        var alerts = root.Entry(Pick("알림 설정", "Notifications"), glyph: MenuGlyph.Alerts).DropDownItems;
        Item(alerts, Pick("Windows 알림", "Windows notifications"),
            () => Store("WindowsNotifications", notify.Windows = !notify.Windows), () => notify.Windows);
        Item(alerts, Pick("24시간 예보", "24h forecast"),
            () => Store("ForecastAlerts", brain.ForecastAlerts = !brain.ForecastAlerts), () => brain.ForecastAlerts);
        alerts.Add("-");
        foreach (int n in new[] { 50, 70, 90 })
            Item(alerts, n + Pick("% 이상", "% or higher"),
                () => Store("ForecastThreshold", brain.Threshold = n), () => brain.Threshold == n);
        alerts.Add("-");
        Item(alerts, Pick("예고음 듣기", "Preview watch sound"), () => Chime.Play(false));
        Item(alerts, Pick("확정음 듣기", "Preview reset sound"), () => Chime.Play(true));

        root.Add("-");
        var channels = root.Entry(Pick("자동 채널 전환", "Channel rotation"), glyph: MenuGlyph.Rotate).DropDownItems;
        foreach (int seconds in new[] { 0, 10, 15, 30, 60 })
            Item(channels, seconds == 0 ? Pick("끄기", "Off") : seconds + Pick("초", " seconds"), () =>
            {
                cycle.Reset();
                page = 0;
                Store("ChannelSeconds", cycle.Seconds = seconds);
            }, () => cycle.Seconds == seconds);
        Item(root, Pick("가끔 딴짓하기", "Idle antics"),
            () => Store("IdlePlay", cycle.Play = !cycle.Play), () => cycle.Play, MenuGlyph.Play);
        ClockMenu();
        menu.Opening += delegate { menuOpen = true; Render(false); };
        menu.Closed += delegate { menuOpen = false; Render(false); };

        Item(root, Pick("Windows 시작 시 실행", "Run at sign-in"), () => Startup(true), () => Startup(false), MenuGlyph.Startup);
        root.Add("-");
        Item(root, Pick("codex-reset.com 열기", "Open codex-reset.com"), Website, glyph: MenuGlyph.Web);
        Item(root, Pick("펫 패키지 저장…", "Save pet package…"), ExportPet, glyph: MenuGlyph.Package);
        Item(root, Pick("ResetCast 정보", "About ResetCast"), () => Updates.UpdateWindow.About(this), glyph: MenuGlyph.Info);
        Item(root, Pick("종료", "Exit"), Close, glyph: MenuGlyph.Exit);
        ContextMenuStrip = menu;
        notify.Menu = menu;
    }

    private bool Startup(bool toggle)
    {
        const string path = @"Software\Microsoft\Windows\CurrentVersion\Run";
        string command = "\"" + Application.ExecutablePath + "\"";
        try
        {
            using var key = toggle ? Registry.CurrentUser.CreateSubKey(path) : Registry.CurrentUser.OpenSubKey(path);
            bool on = string.Equals(key?.GetValue("ResetCast") as string, command, StringComparison.OrdinalIgnoreCase);
            if (!toggle) return on;
            if (on) key.DeleteValue("ResetCast", false);
            else key.SetValue("ResetCast", command);
            return !on;
        }
        catch (Exception error) when (error is UnauthorizedAccessException or System.IO.IOException
                                      or System.Security.SecurityException)
        {
            if (toggle) MessageBox.Show(this, Pick("시작 설정을 저장할 수 없습니다.", "Could not change startup."), Text);
            return false;
        }
    }
}
