using System;
using System.Diagnostics;
using System.Drawing;
using System.Net.NetworkInformation;
using System.Windows.Forms;
using ResetCast.Sources;
using Monitor = System.Windows.Forms.Screen;

namespace ResetCast.Tv;

internal sealed partial class TvWindow : Form
{
    private readonly PersonalSource source;
    private readonly ResetSite site;
    private readonly Settings settings;
    private readonly Brain brain;
    private readonly Notify notify;
    private readonly Timer timer = new Timer();
    private readonly Stopwatch uptime = Stopwatch.StartNew();
    private DateTimeOffset decision, noticeUntil;
    private long celebration = -2000;
    private long dots;
    private bool warmed;
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern bool K32EmptyWorkingSet(IntPtr process);
    private string noticeLine;
    // 리셋 알림은 Brain의 기한으로 화면과 트레이 표시를 함께 끝냅니다.
    private bool ShowingNotice => noticeUntil != default || brain.WatchPriority || brain.Mode is Screen.Landed or Screen.Refill;
    private PersonalStatus status;
    private PersonalState current, before;
    private Renderer renderer;
    private Frame frame;
    private int percent, dpi;
    private float scale;
    private bool hover, live;
    internal bool Presented { get; private set; }

    internal TvWindow(PersonalSource source, ResetSite site, Settings settings, Icon icon)
    {
        this.source = source;
        this.site = site;
        this.settings = settings;
        Text = "ResetCast";
        Icon = icon;
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        TopMost = settings?.Config.Enabled("TopMost") ?? true;
        petMode = string.Equals(settings?.Config["PetMode"], "true", StringComparison.OrdinalIgnoreCase);
        cycle = new IdleCycle(settings?.Config);
        percent = settings?.Config["Size"] switch { "75" => 75, "150" => 150, _ => 100 };
        Size = new Size(240, 200);
        Location = InitialLocation(Monitor.PrimaryScreen.WorkingArea, Size);
        notify = new Notify(icon, settings?.Config, Display, Open);
        brain = new Brain(settings, site.Now, notify.Show) { RequestRead = source.Refresh };
        ConfigureMenu();
        WatchUpdates();
        source.Updated += Personal;
        site.Updated += Global;
        timer.Tick += delegate { Render(false); };
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000 | 0x80; // WS_EX_LAYERED | WS_EX_TOOLWINDOW
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => true;

    protected override void OnShown(EventArgs e)
    {
        SetScale(Surface.GetDpiForWindow(Handle));
        live = true;
        NetworkChange.NetworkAvailabilityChanged += NetworkChanged;
        Restore();
        uptime.Restart();
        Render(true);
        base.OnShown(e);
    }

    internal static float FitScale(int dpi, int percent, Size area) =>
        Math.Min(dpi * percent / 9600f, Math.Min(area.Width / 240f, area.Height / 200f));

    private void SetScale(int dots)
    {
        dpi = dots > 0 ? dots : 96;
        float ratio = FitScale(dpi, percent, Monitor.FromHandle(Handle).WorkingArea.Size);
        if (scale == ratio) return;
        var updated = new Renderer(ratio);
        renderer?.Dispose();
        renderer = updated;
        scale = ratio;
        Size = renderer.Image.Size;
    }

    private void Open()
    {
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        if (Visible) Render(true);
        else Show(); // 두 번째 실행으로 복원할 때도 OnVisibleChanged에서 다시 그립니다.
        BringToFront();
        Activate();
    }

    private bool Display(Notice type)
    {
        var now = site.Now;
        page = 0;
        clickAt = 0;
        cycle.Reset();
        if (type is Notice.Landed or Notice.Away)
        {
            before = current;
            current = null;
            celebration = uptime.ElapsedMilliseconds;
            status = PersonalStatus.Loading;
        }
        noticeLine = type switch
        {
            Notice.Soon => Voice.Pick("예고 시간 임박", "WATCH STARTS SOON"),
            Notice.Change => Voice.Pick("예고 변경", "WATCH UPDATED"),
            Notice.Before => Voice.Pick("한도 충전 임박", "REFILL DUE SOON"),
            Notice.Spare => Voice.Pick("주간 리셋 임박", "WEEKLY RESET SOON"),
            Notice.Grant => Voice.Pick("리셋 적립", "NEW BANKED RESET"),
            Notice.Expire => Voice.Pick("적립 리셋 만료 임박", "CREDIT EXPIRES SOON"),
            _ => null
        };
        noticeUntil = type is Notice.Landed or Notice.Away or Notice.Refill or Notice.Watch or Notice.Change or Notice.Soon
            ? default : now.AddMinutes(1);
        // TV가 숨겨져 있어도 트레이에 알림을 표시해야 확정 후 재조회와 중복 방지가 이어집니다.
        return live;
    }

    internal void Dispatch(Action apply)
    {
        if (!IsHandleCreated || IsDisposed) return;
        try
        {
            BeginInvoke((Action)(() =>
            {
                if (!live) return;
                apply();
                Render(true);
            }));
        }
        catch (InvalidOperationException) { } // 작업자가 응답하는 도중 창이 닫혔습니다.
    }

    private void Global(ResetFeed feed, GlobalState data) => Dispatch(() =>
    {
        if (feed == ResetFeed.Report) return; // 보조 사이트는 화면만 갱신합니다.
        Receive(feed, data, site.StatusCode);
        brain.Global(feed, data, site.Now);
    });

    private void Personal(PersonalStatus result, PersonalState data, DateTimeOffset? requested)
    {
        Dispatch(() =>
        {
            var fresh = result == PersonalStatus.Ready ? data : null;
            if (!brain.Personal(fresh, requested, site.Now)) return;
            if (fresh != null || result == PersonalStatus.NeedCli) current = fresh;
            status = result;
        });
    }

    private void Render(bool changed)
    {
        if (!live) return;
        timer.Stop();
        var now = site.Now;
        long elapsed = uptime.ElapsedMilliseconds;
        ChangePage(elapsed);
        if (changed || now >= decision) decision = brain.Tick(now);
        if (brain.Mode != Screen.Landed) before = null;
        double delay = (decision - now).TotalMilliseconds;
        if (clickAt > elapsed) delay = Math.Min(delay, clickAt - elapsed);
        if (page != 0 && !Holding) delay = Math.Min(delay, automatic - elapsed);
        if (now < noticeUntil) delay = Math.Min(delay, (noticeUntil - now).TotalMilliseconds);
        else
        {
            noticeUntil = default;
            if (!brain.WatchPriority) noticeLine = null;
        }
        notify.Dot(brain.Mode switch
        {
            Screen.Watch => Renderer.Amber, Screen.Landed or Screen.Refill => Renderer.Mint,
            Screen.NoSignal => Renderer.Gray, _ => Renderer.Cyan
        }, InTray && ShowingNotice);
        if (!InTray)
        {
            PaintChannel(now, elapsed, ref delay);
            Presented = renderer.Present(Handle);
            if (frame.Mode != Screen.Clock)
                delay = Math.Min(delay, 60000 - now.ToUnixTimeMilliseconds() % 60000);
        }
        else cycle.Reset();
        // 시작 직후와 첫 펫 동작 도중에는 페이지를 내리지 않습니다. 다음 유휴 갱신 시 한 번만 정리합니다.
        if (!warmed && elapsed >= 12000 && !Holding && cycle.Act == 0 && elapsed - turn >= IdleCycle.TurnMs)
        {
            warmed = true;
            K32EmptyWorkingSet(new IntPtr(-1));
        }
        if (delay > int.MaxValue) return;
        timer.Interval = (int)Math.Max(1, Math.Ceiling(delay));
        timer.Start();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        hover = true;
        if (showingPet && uptime.ElapsedMilliseconds - waveAt >= 1000) waveAt = uptime.ElapsedMilliseconds;
        Render(false);
        base.OnMouseEnter(e);
    }
    protected override void OnMouseLeave(EventArgs e) { hover = false; Render(false); base.OnMouseLeave(e); }

    private static void Website()
    {
        try { Process.Start("https://codex-reset.com/")?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F5) { RefreshData(); e.SuppressKeyPress = true; }
        base.OnKeyDown(e);
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (!live) return;
        // 배율, 해상도, 작업 표시줄 변경 시에만 위치를 다시 계산합니다.
        if (m.Msg == 0x2e0 || m.Msg == 0x7e || m.Msg == 0x1a && m.WParam == (IntPtr)0x2f)
        {
            SetScale(m.Msg == 0x2e0 ? (int)((long)m.WParam & 65535) : Surface.GetDpiForWindow(Handle));
            if (!dragging) Reposition(Monitor.FromHandle(Handle));
            Render(false);
        }
        if (m.Msg == 0x1e || m.Msg == 0x218 && m.WParam == (IntPtr)0x12)
        {
            if (m.Msg == 0x218) brain.Resume(site.Now);
            Recover(m.Msg == 0x1e);
            Render(true);
        }
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (e.CloseReason == CloseReason.UserClosing && Updates.UpdateWindow.DeferExit()) e.Cancel = true;
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            live = false;
            NetworkChange.NetworkAvailabilityChanged -= NetworkChanged;
            source.Updated -= Personal;
            site.Updated -= Global;
            timer.Dispose();
            updates.Dispose();
            StopWeather();
            notify.Dispose();
            menu.Dispose();
            renderer?.Dispose();
        }
        base.Dispose(disposing);
    }
}
