using System;
using System.Windows.Forms;
using Microsoft.Win32;
using static ResetCast.Voice;

namespace ResetCast.Tv;

internal sealed partial class TvWindow
{
    private readonly ContextMenu menu = new ContextMenu();

    private void ConfigureMenu()
    {
        void Item(Menu parent, string name, Action action, Func<bool> check = null)
        {
            var entry = parent.MenuItems.Add(name, (_, __) => action());
            if (check != null) menu.Popup += delegate { entry.Checked = check(); };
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
        Item(menu, Pick("새로고침", "Refresh") + "\tF5", RefreshData);
        var sizes = menu.MenuItems.Add(Pick("크기", "Size"));
        foreach (int n in new[] { 75, 100, 150 })
            Item(sizes, n + "%", () =>
            {
                percent = n;
                SetScale(dpi);
                MoveTo(Location, System.Windows.Forms.Screen.FromHandle(Handle));
                Remember();
                Store("Size", n);
            }, () => percent == n);
        Item(menu, Pick("항상 위", "Always on top"),
            () => Store("TopMost", TopMost = !TopMost), () => TopMost);
        Item(menu, Pick("펫 모드", "Pet mode"), () =>
        {
            page = 0;
            cycle.Reset();
            petMode = !petMode;
            if (!petMode) renderer?.ReleasePet();
            Store("PetMode", petMode);
        }, () => petMode);
        Item(menu, Pick("효과음", "Sound"),
            () => Store("Sound", notify.Sound = !notify.Sound), () => notify.Sound);
        var alerts = menu.MenuItems.Add(Pick("알림 설정", "Notifications"));
        Item(alerts, Pick("Windows 알림", "Windows notifications"),
            () => Store("WindowsNotifications", notify.Windows = !notify.Windows), () => notify.Windows);
        Item(alerts, Pick("24시간 예보", "24h forecast"),
            () => Store("ForecastAlerts", brain.ForecastAlerts = !brain.ForecastAlerts), () => brain.ForecastAlerts);
        alerts.MenuItems.Add("-");
        foreach (int n in new[] { 50, 70, 90 })
            Item(alerts, n + Pick("% 이상", "% or higher"),
                () => Store("ForecastThreshold", brain.Threshold = n), () => brain.Threshold == n);
        alerts.MenuItems.Add("-");
        Item(alerts, Pick("예고음 듣기", "Preview watch sound"), () => Chime.Play(false));
        Item(alerts, Pick("확정음 듣기", "Preview reset sound"), () => Chime.Play(true));

        var channels = menu.MenuItems.Add(Pick("자동 채널 전환", "Channel rotation"));
        foreach (int seconds in new[] { 0, 10, 15, 30, 60 })
            Item(channels, seconds == 0 ? Pick("끄기", "Off") : seconds + Pick("초", " seconds"), () =>
            {
                cycle.Reset();
                page = 0;
                Store("ChannelSeconds", cycle.Seconds = seconds);
            }, () => cycle.Seconds == seconds);
        Item(menu, Pick("가끔 딴짓하기", "Idle antics"),
            () => Store("IdlePlay", cycle.Play = !cycle.Play), () => cycle.Play);
        ClockMenu();
        menu.Popup += delegate { menuOpen = true; Render(false); };
        menu.Collapse += delegate { menuOpen = false; Render(false); };

        Item(menu, Pick("Windows 시작 시 실행", "Run at sign-in"), () => Startup(true), () => Startup(false));
        menu.MenuItems.Add("-");
        Item(menu, Pick("codex-reset.com 열기", "Open codex-reset.com"), Website);
        Item(menu, Pick("펫 패키지 저장…", "Save pet package…"), ExportPet);
        Item(menu, Pick("업데이트 확인", "Check for updates"), () => Updates.UpdateWindow.Check(true, Icon));
        Item(menu, Pick("정보", "About"), () => MessageBox.Show(this,
            "ResetCast  " + Application.ProductVersion + "\n" + Pick(
                "클릭으로 채널 전환 · 더블클릭으로 새로고침\n드래그로 이동 · 우클릭으로 설정",
                "Click to switch channels · Double-click to refresh\nDrag to move · Right-click for options") +
            "\n\n" + Details(), Text));
        Item(menu, Pick("종료", "Exit"), Close);
        ContextMenu = menu;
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
