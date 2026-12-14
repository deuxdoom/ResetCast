using System;
using System.Drawing;
using System.Windows.Forms;
using ResetCast.Sources;
using static ResetCast.Voice;

namespace ResetCast;

// TV 스킨과 독립적으로 동작하는 알림 화면. 시각이 바뀔 때만 타이머를 깨웁니다.
internal sealed class PersonalView : Form
{
    private readonly PersonalSource source;
    private readonly ResetSite site;
    private readonly Brain brain;
    private readonly Notify notify;
    private readonly Timer timer = new Timer();
    private readonly Label header = Line(44), bulletin = Line(58), summary = Line(90), credit = Line(22);
    private readonly Font title = new Font("Consolas", 16, FontStyle.Bold);
    private PersonalStatus status;
    private PersonalState current, before;
    private DateTimeOffset announced, until;
    private string landed, refill, message;
    private bool watchMessage;

    private static Label Line(int height) => new Label
    {
        Dock = DockStyle.Top, Height = height, TextAlign = ContentAlignment.MiddleCenter,
        UseMnemonic = false, Padding = new Padding(6, 0, 6, 0)
    };

    internal PersonalView(PersonalSource source, ResetSite site, Settings settings, Icon icon)
    {
        this.source = source;
        this.site = site;
        Text = "ResetCast";
        Icon = icon;
        ClientSize = new Size(300, 260);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        KeyPreview = true;
        BackColor = Color.FromArgb(25, 31, 37);
        ForeColor = Color.WhiteSmoke;
        header.Font = title;
        bulletin.BackColor = Color.FromArgb(34, 43, 51);
        credit.ForeColor = Color.Silver;
        var refresh = new Button
        {
            Dock = DockStyle.Bottom, Height = 38, FlatStyle = FlatStyle.Flat,
            Text = Pick("개인 한도 새로고침 (F5)", "Refresh limits (F5)"),
            BackColor = Color.FromArgb(41, 53, 63)
        };
        refresh.FlatAppearance.BorderSize = 0;
        refresh.Click += delegate { source.Refresh(); };
        Controls.AddRange(new Control[] { credit, summary, bulletin, header, refresh });
        notify = new Notify(icon, settings?.Config, Display, Open);
        brain = new Brain(settings, site.Now, notify.Show) { RequestRead = source.Refresh };
        foreach (Control control in new[] { header, bulletin, summary, credit })
            control.Click += delegate { brain.Acknowledge(); UpdateScreen(); };
        timer.Tick += delegate { UpdateScreen(); };
        Shown += delegate { UpdateScreen(); };
        source.Updated += Personal;
        site.Updated += Global;
    }

    private void Open()
    {
        if (WindowState == FormWindowState.Minimized) WindowState = FormWindowState.Normal;
        Activate();
    }

    private bool Display(Notice type, string text)
    {
        var now = site.Now;
        if (type is Notice.Landed or Notice.Away)
        {
            landed = text;
            before = current;
            current = null;
            announced = now;
            status = PersonalStatus.Loading;
            message = null;
        }
        else if (type == Notice.Refill)
        {
            refill = text;
            message = null;
        }
        else if (type is Notice.Watch or Notice.Forecast) message = null;
        else
        {
            watchMessage = type is Notice.Change or Notice.Soon;
            message = text;
            until = now.AddMinutes(1);
        }
        bulletin.Text = text;
        if (type <= Notice.Forecast) credit.Text = Notify.Source;
        if (!Visible || WindowState == FormWindowState.Minimized) return false;
        bulletin.Refresh();
        return true;
    }

    private void Dispatch(Action apply)
    {
        if (!IsHandleCreated || IsDisposed) return;
        try
        {
            BeginInvoke((Action)(() =>
            {
                if (IsDisposed) return;
                apply();
                UpdateScreen();
            }));
        }
        catch (InvalidOperationException) { } // 갱신 중 창이 닫혔습니다.
    }

    private void Global(ResetFeed feed, GlobalState data) =>
        Dispatch(() => brain.Global(feed, data, site.Now));

    private void Personal(PersonalStatus result, PersonalState data, DateTimeOffset? requested)
    {
        Dispatch(() =>
        {
            var fresh = result == PersonalStatus.Ready ? data : null;
            brain.Personal(fresh, requested, site.Now);
            if (status == PersonalStatus.Loading && announced != default &&
                (requested == null || requested < announced)) return;
            current = fresh;
            status = result;
        });
    }

    private void UpdateScreen()
    {
        timer.Stop();
        var now = site.Now;
        var next = brain.Tick(now);
        var mode = brain.Mode;
        var global = brain.GlobalData;
        header.Text = mode switch
        {
            Screen.NoSignal => "NO SIGNAL", Screen.OnAir => "ON AIR",
            _ => mode.ToString().ToUpperInvariant()
        };
        header.ForeColor = mode switch
        {
            Screen.Watch or Screen.Forecast => Color.FromArgb(255, 200, 105),
            Screen.NoSignal => Color.Silver, _ => Color.FromArgb(112, 239, 200)
        };
        if (now >= until || watchMessage && !global.Watch(now)) message = null;
        if (message != null && until < next) next = until;
        bool showGlobal = mode is Screen.Watch or Screen.Landed or Screen.Forecast;
        credit.Text = showGlobal ? Notify.Source : "";
        bulletin.Text = mode switch
        {
            Screen.Landed => landed + PersonalChange(),
            Screen.Watch => Watch(global.Window, false),
            Screen.Refill => refill,
            Screen.Forecast when global.Probability24 != null => Forecast(global, now),
            Screen.Forecast => Pick("리셋 유력 시간대입니다.", "Likely reset window."),
            Screen.NoSignal => Pick("데이터를 기다리고 있습니다.", "Waiting for data."),
            _ => Pick("새 리셋 신호를 기다리고 있습니다.", "Listening for a reset.")
        };
        if (message != null && mode != Screen.Landed) bulletin.Text = message;
        if (mode != Screen.Landed) before = null;
        summary.Text = Summary();
        if (next != DateTimeOffset.MaxValue)
        {
            double ms = (next - site.Now).TotalMilliseconds;
            timer.Interval = (int)Math.Max(1, Math.Min(int.MaxValue, Math.Ceiling(ms)));
            timer.Start();
        }
    }

    private string PersonalChange()
    {
        if (before == null || current == null || status != PersonalStatus.Ready) return "";
        bool shortDrop = current.FiveHour?.UsedPercent < before.FiveHour?.UsedPercent;
        bool weekDrop = current.Weekly?.UsedPercent < before.Weekly?.UsedPercent;
        if (shortDrop || weekDrop)
        {
            string what = shortDrop && weekDrop ? Limit(false) + " · " + Limit(true) : Limit(weekDrop);
            return "\n" + what + Pick(" 사용률이 낮아졌습니다.", " usage decreased.");
        }
        if (current.FiveHour == null && current.Weekly == null ||
            current.FiveHour?.UsedPercent != before.FiveHour?.UsedPercent ||
            current.Weekly?.UsedPercent != before.Weekly?.UsedPercent) return "";
        return Pick("\n내 한도 사용률은 그대로입니다.", "\nYour usage is unchanged.");
    }

    private string Summary()
    {
        string Describe(bool week, Window w, Window prior, bool unknown)
        {
            if (w == null && !unknown) return "";
            string text = Limit(week) + "  ";
            if (w != null)
            {
                if (prior?.UsedPercent > w.UsedPercent) text += prior.UsedPercent + "% → ";
                text += w.UsedPercent + Pick("% 사용", "% used");
                if (w.ResetsAt > site.Now)
                    text += Pick("   리셋 예정 ", "   Due ") + w.ResetsAt.Value.ToLocalTime().ToString("MM/dd HH:mm");
                if (!unknown && brain.Checking(week, site.Now)) text += Pick("   확인 중", "   Checking");
            }
            if (unknown) text += Pick("  미확인", "  Unverified");
            return text + "\n";
        }
        string details = Describe(false, current?.FiveHour, before?.FiveHour, brain.ShortUnknown) +
                         Describe(true, current?.Weekly, before?.Weekly, brain.WeekUnknown);
        details += status switch
        {
            PersonalStatus.NeedCli => Pick("Codex CLI 필요", "Codex CLI required"),
            PersonalStatus.Failed => Pick("개인 한도 조회 실패", "Could not check your limits"),
            PersonalStatus.Loading => Pick("개인 한도 확인 중…", "Checking your limits…"),
            _ => current?.AvailableCount is int n ? Pick("리셋 크레딧  ", "Banked resets  ") + n : ""
        };
        return details.Length == 0 ? Pick("보고된 한도 없음", "No reported limits") : details.TrimEnd();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F5)
        {
            source.Refresh();
            e.SuppressKeyPress = true;
        }
        base.OnKeyDown(e);
    }

    protected override void WndProc(ref Message message)
    {
        const int powerBroadcast = 0x218, resumeAutomatic = 0x12;
        if (message.Msg == powerBroadcast && message.WParam == (IntPtr)resumeAutomatic && brain != null)
        {
            brain.Resume(site.Now);
            site.Resume();
            source.Refresh();
            UpdateScreen();
        }
        base.WndProc(ref message);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && !IsDisposed)
        {
            source.Updated -= Personal;
            site.Updated -= Global;
            timer.Dispose();
            notify.Dispose();
            title.Dispose();
        }
        base.Dispose(disposing);
    }
}
