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
    private DateTimeOffset decision, announced, messageUntil;
    private long celebration = -2000;
    private long dots;
    private bool warmed;
    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern bool K32EmptyWorkingSet(IntPtr process);
    private string message, noticeLine;
    private PersonalStatus status;
    private PersonalState current, before;
    private Renderer renderer;
    private Frame frame;
    private int percent, dpi;
    private float scale;
    private bool hover, live;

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
        percent = settings?.Config["Size"] switch { "75" => 75, "150" => 150, _ => 100 };
        var area = Monitor.PrimaryScreen.WorkingArea;
        Location = new Point(area.Right - 260, area.Bottom - 220);
        notify = new Notify(icon, settings?.Config, Display, Open);
        brain = new Brain(settings, site.Now, notify.Show) { RequestRead = source.Refresh };
        ConfigureMenu();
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

    private void SetScale(int dots)
    {
        dpi = dots > 0 ? dots : 96;
        float ratio = dpi * percent / 9600f;
        if (scale == ratio) return;
        var updated = new Renderer(ratio);
        renderer?.Dispose();
        renderer = updated;
        scale = ratio;
        Size = renderer.Image.Size;
    }

    private void Open()
    {
        Show();
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        BringToFront();
        Activate();
        Render(true);
    }

    private bool Display(Notice type, string text)
    {
        var now = site.Now;
        page = 0;
        if (type is Notice.Landed or Notice.Away)
        {
            before = current;
            current = null;
            announced = now;
            celebration = uptime.ElapsedMilliseconds;
            status = PersonalStatus.Loading;
        }
        message = text;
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
        messageUntil = now.AddMinutes(1);
        return live && Visible && WindowState != FormWindowState.Minimized;
    }

    private void Dispatch(Action apply)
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
            if (fresh != null) personalAt = site.Now;
            brain.Personal(fresh, requested, site.Now);
            if (status == PersonalStatus.Loading && announced != default &&
                (requested == null || requested < announced)) return;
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
        if (now >= messageUntil) message = noticeLine = null;
        if (brain.Mode != Screen.Landed) before = null;
        double delay = (decision - now).TotalMilliseconds;
        if (clickAt > elapsed) delay = Math.Min(delay, clickAt - elapsed);
        if (page != 0) delay = Math.Min(delay, automatic - elapsed);
        if (message != null) delay = Math.Min(delay, (messageUntil - now).TotalMilliseconds);
        if (Visible && WindowState != FormWindowState.Minimized)
        {
            if (frame.Mode != brain.Mode) dots = elapsed;
            frame = Compose(now, elapsed);
            double boot = Math.Min(1, elapsed / 400.0);
            double burst = frame.Mode == Screen.Landed ? Math.Min(1, (elapsed - celebration) / 1200.0) : 1;
            bool pet = PetFrame(elapsed, ref delay);
            if (!pet) renderer.Draw(frame, boot, burst);
            renderer.Present(Handle);
            notify.Dot(brain.Mode switch
            {
                Screen.Watch => Renderer.Amber, Screen.Landed or Screen.Refill => Renderer.Mint,
                Screen.NoSignal => Renderer.Gray, _ => Renderer.Cyan
            });
            if (changed) tip.SetToolTip(this, Details());
            void Cycle(int ms) => delay = Math.Min(delay, ms - elapsed % ms);
            delay = Math.Min(delay, 60000 - now.ToUnixTimeMilliseconds() % 60000);
            if (!pet && (boot < 1 || burst < 1)) Cycle(33);
            else if (frame.Mode == Screen.Watch) Cycle(500);
            else if (!pet && elapsed - dots < 3000 && frame.Head.StartsWith("LOADING", StringComparison.Ordinal)) Cycle(1000);
            else if (Public(frame.Mode)) Cycle(5000);
        }
        // 최초 CLR·셸·HTTPS 초기화 페이지를 한 번만 반환합니다. 반복 정리는 페이지 폴트를 유발합니다.
        if (!warmed)
        {
            if (elapsed < 6000) delay = Math.Min(delay, 6000 - elapsed);
            else
            {
                warmed = true;
                K32EmptyWorkingSet(new IntPtr(-1));
            }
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
        if (m.Msg == 0x2e0) // WM_DPICHANGED
        {
            SetScale((int)((long)m.WParam & 65535));
            Render(false);
        }
        if (m.Msg == 0x1e || m.Msg == 0x218 && m.WParam == (IntPtr)0x12)
        {
            if (m.Msg == 0x218) brain.Resume(site.Now);
            Recover(m.Msg == 0x1e);
            Render(true);
        }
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
            notify.Dispose();
            tip.Dispose();
            menu.Dispose();
            renderer?.Dispose();
        }
        base.Dispose(disposing);
    }
}
