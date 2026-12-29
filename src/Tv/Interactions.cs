using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Monitor = System.Windows.Forms.Screen;

namespace ResetCast.Tv;

internal sealed partial class TvWindow
{
    private Point anchor, origin;
    private bool pressed, dragging, defaultCorner;
    private long clickAt, automatic;
    private int page;
    private bool Holding => hover || pressed || dragging || clickAt != 0 || menuOpen || choosing;
    private bool InTray => live && (!Visible || WindowState == FormWindowState.Minimized);

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        if (!live || Disposing) return;
        if (!Visible)
        {
            // 숨기기 직전의 클릭과 전환이 복원 후에 이어지지 않게 합니다.
            hover = pressed = dragging = false;
            clickAt = 0;
            channel = 0;
            turn = -IdleCycle.TurnMs;
        }
        Render(Visible);
    }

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
            Capture = false;
            if (choose) ChooseCity();
            Render(false);
        }
        base.OnMouseUp(e);
    }

    protected override void OnMouseCaptureChanged(EventArgs e)
    {
        if (!Capture && pressed) dragging = pressed = false;
        base.OnMouseCaptureChanged(e);
    }

    private void ChangePage(long ms)
    {
        if (clickAt > 0 && ms >= clickAt)
        {
            clickAt = 0;
            if (brain.Mode is Screen.Landed or Screen.Refill) { brain.Acknowledge(); page = 0; decision = default; }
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
}
