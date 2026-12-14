using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;
using ResetCast.Tv;
using static ResetCast.Voice;
using Monitor = System.Windows.Forms.Screen;

namespace ResetCast.Updates;

// TV 본체 모양의 창 하나에서 새 버전 안내, 진행 단계, 결과를 픽셀 화면으로 보여 줍니다.
internal sealed partial class UpdateWindow : Form
{
    private const int Scan = 0, Offer = 1, Latest = 2, Busy = 3, Failed = 4, Info = 5;
    private static UpdateWindow open;
    private static bool checking, automatic;
    private Release release;
    private Surface surface;
    private float scale;
    private int phase, step = -1, percent, hover = -1, pressed = -1;
    private bool quiet, exit;
    private CancellationTokenSource cancel;
    private TvWindow widget;

    internal static void About(TvWindow owner)
    {
        if (open != null) { open.Activate(); return; }
        Open(new UpdateWindow(null, owner.Icon)
        {
            widget = owner, phase = Info, Text = Pick("ResetCast 정보", "About ResetCast")
        }, false);
    }

    internal UpdateWindow(Release release, Icon icon)
    {
        this.release = release;
        phase = release == null ? Scan : Offer;
        Text = "ResetCast " + Pick("업데이트", "Update");
        Icon = icon;
        FormBorderStyle = FormBorderStyle.None;
        MaximizeBox = false;
        StartPosition = FormStartPosition.Manual;
    }

    // 자동 확인은 새 버전이 있을 때만, 메뉴에서 연 확인은 결과와 관계없이 창을 보여 줍니다.
    internal static void Check(bool manual, TvWindow owner)
    {
        if (manual ? open?.phase != Info : open != null) return;
        // 자동 확인 중 메뉴를 열면 진행 중인 요청을 공유합니다. 닫은 창은 다시 열지 않습니다.
        if (manual)
        {
            automatic = false;
            open.Text = "ResetCast " + Pick("업데이트", "Update");
            open.Set(Scan, -1);
        }
        if (checking) return;
        checking = true;
        automatic = !manual;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            var found = Release.Latest(out bool failed);
            owner.Dispatch(() =>
            {
                checking = false;
                if (open == null && found != null && automatic) Open(new UpdateWindow(found, owner.Icon), true);
                else if (open?.phase == Scan)
                {
                    open.release = found;
                    open.Set(found != null ? Offer : failed ? Failed : Latest, -1);
                }
            });
        });
    }

    private static void Open(UpdateWindow window, bool quiet)
    {
        open = window;
        window.quiet = quiet;
        window.FormClosed += delegate { if (open == window) open = null; };
        window.Show();
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= 0x80000; // WS_EX_LAYERED
            return cp;
        }
    }

    protected override bool ShowWithoutActivation => quiet;

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        var area = Monitor.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(area.X + area.Width / 2, area.Y + area.Height / 2);
        Fit(Surface.GetDpiForWindow(Handle), null);
    }

    private void Fit(int dpi, Point? at)
    {
        scale = (dpi > 0 ? dpi : 96) / 96f;
        surface?.Dispose();
        surface = new Surface((int)Math.Ceiling(W * scale), (int)Math.Ceiling(H * scale));
        var size = surface.Image.Size;
        var area = Monitor.FromHandle(Handle).WorkingArea;
        Bounds = new Rectangle(at ?? new Point(area.X + (area.Width - size.Width) / 2,
                                               area.Y + (area.Height - size.Height) / 2), size);
        Redraw();
    }

    internal void Set(int phase, int step)
    {
        if (phase != this.phase)
        {
            pressed = hover = -1;
            Cursor = Cursors.Default;
        }
        this.phase = phase;
        this.step = step;
        Redraw();
    }

    private void Redraw()
    {
        if (surface == null || !IsHandleCreated) return;
        using (var graphics = Graphics.FromImage(surface.Image))
        {
            graphics.ScaleTransform(scale, scale);
            Draw(graphics);
        }
        surface.Present(Handle);
    }

    // 받기와 확인을 마친 뒤에만 실행 파일을 바꾸고, 새 버전이 시작 신호를 보내면 이 위젯을 종료합니다.
    private void Install()
    {
        cancel = new CancellationTokenSource();
        percent = 0;
        Set(Busy, 0);
        var context = SynchronizationContext.Current;
        string exe = Application.ExecutablePath, fresh = exe + "." + Path.GetRandomFileName();
        ThreadPool.QueueUserWorkItem(_ =>
        {
            int at = 0, last = -1;
            void Next(int value) => context.Post(state => Set(Busy, (int)state), at = value);
            try
            {
                release.Fetch(fresh, p => { if (p != last) context.Post(state => { percent = (int)state; Redraw(); }, last = p); },
                              cancel.Token);
                // UI가 마지막 취소·닫기 입력을 처리한 후에만 파일 교체 단계로 진입합니다.
                context.Send(__ => Set(Busy, 1), null);
                cancel.Token.ThrowIfCancellationRequested();
                at = 1;
                if (!release.Check(fresh)) throw new InvalidDataException();
                Next(2);
                if (release.Restart(exe, fresh, Next)) at = 5;
            }
            catch (Exception) { } // 업데이트 실패가 위젯까지 종료하지 않도록 어떤 예외든 해당 단계의 실패로 표시합니다.
            if (at != 5)
                try { File.Delete(fresh); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            context.Post(state =>
            {
                phase = Failed;
                if (at == 5 || exit) Application.Exit();
                else if (cancel.IsCancellationRequested) Close();
                else Set(Failed, at);
            }, null);
        });
    }

    private void Act(int index)
    {
        if (index == 2 || index == 1 && phase == Failed)
        {
            try { System.Diagnostics.Process.Start(phase == Info ? Release.Repository : Release.Page)?.Dispose(); }
            catch (System.ComponentModel.Win32Exception) { }
        }
        else if (index == 1 && phase == Info) Check(true, widget);
        else if (index == 1 && phase == Offer) Install();
        else if (phase == Busy) { if (index == 0 && step == 0) cancel.Cancel(); }
        else if (index >= 0) Close();
    }

    private int Hit(Point p)
    {
        for (int i = 0; i < hits.Length; i++)
            if (hits[i].Contains(p.X / scale, p.Y / scale)) return i;
        return -1;
    }

    private void Hover(int index)
    {
        if (hover == index) return;
        hover = index;
        Cursor = index < 0 ? Cursors.Default : Cursors.Hand;
        Redraw();
    }

    protected override void OnMouseMove(MouseEventArgs e) { Hover(Hit(e.Location)); base.OnMouseMove(e); }
    protected override void OnMouseLeave(EventArgs e) { Hover(-1); base.OnMouseLeave(e); }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) pressed = Hit(e.Location);
        base.OnMouseDown(e);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left && pressed == Hit(e.Location)) Act(pressed);
        pressed = -1;
        base.OnMouseUp(e);
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.Tab || keyData == (Keys.Shift | Keys.Tab))
        {
            int next = hover < 0 ? 1 : hover;
            for (int i = 0; i < hits.Length; i++)
            {
                next = (next + (keyData == Keys.Tab ? 1 : 2)) % 3;
                if (!hits[next].IsEmpty) { Hover(next); break; }
            }
            return true;
        }
        if (keyData is not (Keys.Enter or Keys.Space or Keys.Escape)) return base.ProcessCmdKey(ref msg, keyData);
        // 계속 누른 Enter가 '업데이트 확인'에서 '지금 업데이트'로 이어지지 않게 합니다.
        if (((long)msg.LParam & (1 << 30)) == 0) Act(keyData == Keys.Escape ? 0 : hover < 0 ? 1 : hover);
        return true;
    }

    // 트레이 종료도 내려받기 취소와 임시 파일 정리가 끝날 때까지 기다립니다.
    internal static bool DeferExit()
    {
        if (open?.phase != Busy) return false;
        if (open.step == 0)
        {
            open.exit = true;
            open.cancel.Cancel();
        }
        return true;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (phase == Busy && e.CloseReason == CloseReason.UserClosing)
        {
            if (step == 0) cancel.Cancel();
            e.Cancel = true;
        }
        base.OnFormClosing(e);
    }

    protected override void WndProc(ref Message m)
    {
        // 직접 그린 창의 빈 곳은 드래그만 허용합니다. 제목 표시줄 더블클릭으로 최대화하지 않습니다.
        if (m.Msg == 0xa3 && m.WParam == (IntPtr)2) return; // WM_NCLBUTTONDBLCLK, HTCAPTION
        base.WndProc(ref m);
        long l = (long)m.LParam;
        // 단추와 링크 밖을 끌면 창을 옮깁니다.
        if (m.Msg == 0x84 && m.Result == (IntPtr)1 && Hit(PointToClient(new Point((short)l, (short)(l >> 16)))) < 0)
            m.Result = (IntPtr)2;
        else if (m.Msg == 0x2e0) // WM_DPICHANGED
            Fit((int)((long)m.WParam & 0xffff), new Point(Marshal.ReadInt32(m.LParam), Marshal.ReadInt32(m.LParam, 4)));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            cancel?.Dispose();
            surface?.Dispose();
            font.Dispose();
            small.Dispose();
            bold.Dispose();
            fill.Dispose();
        }
        base.Dispose(disposing);
    }
}
