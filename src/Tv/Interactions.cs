using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ResetCast.Sources;
using static ResetCast.Voice;
using Monitor = System.Windows.Forms.Screen;

namespace ResetCast.Tv;

internal sealed partial class TvWindow
{
    private readonly ToolTip tip = new ToolTip { AutoPopDelay = 20000, InitialDelay = 350, ShowAlways = true };
    private Point anchor, origin;
    private bool pressed, dragging, defaultCorner;
    private long clickAt, automatic;
    private int page;
    private bool Holding => hover || pressed || dragging || clickAt != 0 || menuOpen || choosing;
    private DateTimeOffset? personalAt, globalAt;

    private void Save(IniFile file)
    {
        try { file?.Save(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            settings?.Log.Write(LogEvent.SettingsError);
        }
    }

    // 스크린샷의 가로 5%, 세로 7% 여백을 작업 영역에 적용합니다. 좌표는 이미 장치 픽셀입니다.
    internal static Point InitialLocation(Rectangle area, Size widget) => new Point(
        Math.Max(area.Left, area.Right - widget.Width - (int)Math.Round(area.Width * .05)),
        Math.Max(area.Top, area.Bottom - widget.Height - (int)Math.Round(area.Height * .07)));

    private void Restore()
    {
        var state = settings?.State;
        var monitor = Monitor.PrimaryScreen;
        foreach (var screen in Monitor.AllScreens)
            if (screen.DeviceName == state?["Display"]) monitor = screen;
        var area = monitor.WorkingArea;
        if (int.TryParse(state?[monitor.DeviceName + ".X"], out int x) &&
            int.TryParse(state?[monitor.DeviceName + ".Y"], out int y))
            MoveTo(new Point(area.Left + x, area.Top + y), monitor);
        else
        {
            defaultCorner = true;
            Location = InitialLocation(area, Size);
        }
    }

    private void Reposition(Monitor monitor)
    {
        if (defaultCorner) Location = InitialLocation(monitor.WorkingArea, Size);
        else MoveTo(Location, monitor);
    }

    private void MoveTo(Point target, Monitor monitor)
    {
        var area = monitor.WorkingArea;
        int Snap(int position, int start, int end) =>
            position <= start + 12*scale ? start : position >= end - 12*scale ? Math.Max(start, end) : position;
        Location = new Point(Snap(target.X, area.Left, area.Right - Width),
                             Snap(target.Y, area.Top, area.Bottom - Height));
    }

    private void Remember()
    {
        if (settings == null) return;
        var screen = Monitor.FromHandle(Handle);
        var state = settings.State;
        state["Display"] = screen.DeviceName;
        state[screen.DeviceName + ".X"] = (Left - screen.WorkingArea.Left).ToString();
        state[screen.DeviceName + ".Y"] = (Top - screen.WorkingArea.Top).ToString();
        Save(state);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        if (e.Clicks >= 2)
        {
            clickAt = 0;
            pressed = false;
            RefreshData();
            return;
        }
        anchor = PointToScreen(e.Location);
        origin = Location;
        pressed = true;
        Capture = true;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        if (!pressed) return;
        var at = PointToScreen(e.Location);
        int dx = at.X - anchor.X, dy = at.Y - anchor.Y;
        if (!dragging && Math.Abs(dx) < SystemInformation.DragSize.Width &&
            Math.Abs(dy) < SystemInformation.DragSize.Height) return;
        if (!dragging)
        {
            dragging = true;
            defaultCorner = false;
            tip.Active = false;
            clickAt = 0;
        }
        MoveTo(new Point(origin.X + dx, origin.Y + dy), Monitor.FromPoint(at));
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && pressed)
        {
            pressed = false;
            bool choose = false;
            if (dragging) Remember();
            else if (frame.Mode == Screen.Clock && city == null && e.Y / scale is >= 98 and <= 130) choose = true;
            else if (frame.Mode == Screen.Clock && weather != null && e.Y / scale is >= 118 and <= 130) WeatherLink();
            else if (Public(frame.Mode) && e.Y / scale is >= 110 and <= 130) Website();
            else clickAt = uptime.ElapsedMilliseconds + SystemInformation.DoubleClickTime;
            dragging = false;
            tip.Active = true;
            Capture = false;
            if (choose) ChooseCity();
            Render(false);
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if (!Capture && pressed)
        {
            dragging = pressed = false;
            tip.Active = true;
        }
        base.OnMouseCaptureChanged(e);
    }

    private void ChangePage(long ms)
    {
        if (clickAt > 0 && ms >= clickAt)
        {
            clickAt = 0;
            if (brain.Mode == Screen.Landed) { brain.Acknowledge(); page = 0; decision = default; }
            else if (channel == IdleCycle.Remaining) page = clockMode == "off" ? 1 : IdleCycle.Clock;
            else page = showingPet ? 1 : frame.Mode == Screen.Forecast ? 3 : frame.Mode == Screen.OnAir ? 2 : 1;
            automatic = ms + 30000;
        }
        if (!Holding && ms >= automatic) page = 0;
    }

    private void RefreshData()
    {
        source.Refresh();
        site.Resume();
        Render(true);
    }

    private string Details()
    {
        string Time(DateTimeOffset? at) => at?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "—";
        string WindowLine(Window w, bool week)
        {
            if (w == null) return "";
            string value = w.UsedPercent + Pick("% 사용", "% used");
            var prior = week ? before?.Weekly : before?.FiveHour;
            if (prior?.UsedPercent > w.UsedPercent) value = prior.UsedPercent + "% → " + value;
            if (week ? brain.WeekUnknown : brain.ShortUnknown) value += Pick(" · 미확인", " · Unverified");
            return Limit(week) + Pick(" 리셋 · ", " reset · ") + Time(w.ResetsAt) + "  (" + value + ")\n";
        }
        string details = status switch
        {
            PersonalStatus.NeedCli => Pick("Codex CLI 필요\n", "Codex CLI required\n"),
            PersonalStatus.Failed => Pick("개인 한도 조회 실패\n", "Could not check your limits\n"),
            PersonalStatus.Loading => Pick("개인 한도 확인 중…\n", "Checking your limits…\n"),
            _ => ""
        };
        details += WindowLine(current?.FiveHour, false) + WindowLine(current?.Weekly, true);
        if (current?.AvailableCount is int n) details += Pick("적립 리셋 · ", "Banked resets · ") + n + "\n";
        var g = brain.GlobalData;
        if (g.Watch(site.Now))
            details += Pick("예고 · ", "Watch · ") + Time(g.Window?.Start) + " – " + Time(g.Window?.End ?? g.Window?.Target) + "\n";
        if (message != null && site.Now < messageUntil) details += message + "\n";
        if (site.Announcement is string report) details += "opentherank.com · " + report + "\n";
        if (brain.Mode == Screen.Landed) details += Outcome() + "\n";
        string provider = "Codex CLI";
        if (current?.ViaWham == true) provider = "WHAM";
        return details + provider + " · " + Time(personalAt) + "\n" + Notify.Source + " · " + Time(globalAt) + WeatherInfo();
    }
}
