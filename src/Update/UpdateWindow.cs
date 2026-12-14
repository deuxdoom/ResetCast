using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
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
    private const int Scan = 0, Offer = 1, Latest = 2, Busy = 3, Failed = 4;
    private static UpdateWindow open;
    private Release release;
    private Surface surface;
    private float scale;
    private int phase, step = -1, percent, hover = -1;
    private bool quiet;
    private volatile bool cancel;

    internal UpdateWindow(Release release, Icon icon)
    {
        this.release = release;
        phase = release == null ? Scan : Offer;
        Text = "ResetCast " + Pick("업데이트", "Update");
        Icon = icon;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
    }

    // 자동 확인은 새 버전이 있을 때만, 메뉴에서 연 확인은 결과와 관계없이 창을 보여 줍니다.
    internal static void Check(bool manual, Icon icon)
    {
        if (open != null)
        {
            if (manual) open.Activate();
            return;
        }
        var context = SynchronizationContext.Current;
        if (manual) Open(new UpdateWindow(null, icon), false);
        ThreadPool.QueueUserWorkItem(_ =>
        {
            var found = Release.Latest(out bool failed);
            context.Post(__ =>
            {
                if (open == null && found != null && !manual) Open(new UpdateWindow(found, icon), true);
                else if (open?.phase == Scan)
                {
                    open.release = found;
                    open.Set(found != null ? Offer : failed ? Failed : Latest, -1);
                }
            }, null);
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
        cancel = false;
        percent = 0;
        Set(Busy, 0);
        var context = SynchronizationContext.Current;
        string exe = Application.ExecutablePath, fresh = exe + ".new";
        ThreadPool.QueueUserWorkItem(_ =>
        {
            int at = 0, last = -1;
            void Next(int value) => context.Post(state => Set(Busy, (int)state), at = value);
            try
            {
                release.Fetch(fresh, p => { if (p != last) context.Post(state => { percent = (int)state; Redraw(); }, last = p); },
                              () => cancel);
                Next(1);
                if (!release.Check(fresh)) throw new InvalidDataException();
                Next(2);
                Release.Replace(exe, fresh);
                Next(3);
                if (Release.Restart(exe)) at = 4;
            }
            catch (OperationCanceledException) { at = -2; }
            catch (Exception) { } // 업데이트 실패가 위젯까지 종료하지 않도록 어떤 예외든 해당 단계의 실패로 표시합니다.
            if (at != 4)
                try { File.Delete(fresh); }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
            context.Post(state =>
            {
                if (at == 4) Application.Exit();
                else if (at == -2) Close();
                else Set(Failed, at);
            }, null);
        });
    }

    private void Act(int index)
    {
        if (index == 2 || index == 1 && phase == Failed)
        {
            try { System.Diagnostics.Process.Start(Release.Page)?.Dispose(); }
            catch (System.ComponentModel.Win32Exception) { }
        }
        else if (index == 1 && phase == Offer) Install();
        else if (phase == Busy) cancel |= index == 0 && step == 0;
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

    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Left) Act(Hit(e.Location));
        base.OnMouseUp(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode is Keys.Escape or Keys.Enter) Act(e.KeyCode == Keys.Enter ? 1 : 0);
        base.OnKeyDown(e);
    }

    // 파일을 바꾸는 동안에는 사용자가 창을 닫아 위젯 없이 남지 않게 합니다.
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        e.Cancel |= phase == Busy && step > 0 && e.CloseReason == CloseReason.UserClosing;
        base.OnFormClosing(e);
    }

    protected override void WndProc(ref Message m)
    {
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
            surface?.Dispose();
            font.Dispose();
            small.Dispose();
            bold.Dispose();
            fill.Dispose();
        }
        base.Dispose(disposing);
    }
}
