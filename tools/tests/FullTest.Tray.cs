using System;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using ResetCast.Sources;
using ResetCast.Tv;
using MenuGlyph = ResetCast.Tv.MenuGlyph;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    // --tray-test는 실제 창을 여는 별도 시험입니다. 조회 작업자를 시작하지 않고 모의 공지를 넣습니다.
    private static void TrayChecks()
    {
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        using var icon = Icon.ExtractAssociatedIcon(typeof(TvWindow).Assembly.Location);
        foreach (string locale in new[] { "ko-KR", "en-US" })
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
            using var site = new ResetSite(null);
            using var source = new PersonalSource(null, () => site.Now);
            using var widget = new TvWindow(source, site, null, icon);
            widget.Shown += delegate { widget.BeginInvoke((Action)(() => CheckTray(widget, site))); };
            Application.Run(widget);
            Require(widget.IsDisposed, "exit while hidden");
        }
        Console.WriteLine("ResetCast tray scenarios passed");
    }

    private static void CheckTray(TvWindow widget, ResetSite site)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        T Field<T>(object obj, string name) => (T)obj.GetType().GetField(name, flags).GetValue(obj);
        var notify = Field<Notify>(widget, "notify");
        var tray = Field<NotifyIcon>(notify, "tray");
        var timer = Field<Timer>(widget, "timer");
        var menu = widget.ContextMenuStrip;
        var position = widget.Bounds;
        var handle = widget.Handle;
        Field<Timer>(widget, "updates").Stop();
        notify.Windows = notify.Sound = false;
        Require(menu == tray.ContextMenuStrip && widget.Presented, "shared tray menu");

        void Click(MenuGlyph glyph, string text)
        {
            if (widget.Visible) menu.Show(widget, Point.Empty);
            else menu.Show(new Point(20, 20));
            var item = menu.Items.Cast<ToolStripItem>().Single(i => Equals(i.Tag, glyph));
            Require(item.Text == text, "tray command " + glyph);
            item.PerformClick();
            if (!menu.IsDisposed) menu.Close();
        }
        string hide = Voice.Pick("트레이로 숨기기", "Hide to tray");
        Click(MenuGlyph.Hide, hide);
        Require(!widget.Visible && tray.Visible && !timer.Enabled, "hidden without animation");

        int reads = 0;
        Field<Brain>(widget, "brain").RequestRead = () => reads++;
        var feed = Field<Action<ResetFeed, GlobalState>>(site, "Updated");
        var reset = new GlobalState
        {
            Kind = "reset", ResetId = "sample", ResetAt = site.Now, PushUntil = site.Now.AddMinutes(5)
        };
        feed(ResetFeed.Push, reset);
        feed(ResetFeed.Push, reset);
        Application.DoEvents();
        Require(!widget.Visible && reads == 1 && timer.Enabled && timer.Interval > 1000 &&
                tray.Text == Voice.Pick("ResetCast · 새 알림", "ResetCast · New alert") &&
                Field<int>(notify, "color") == Renderer.Mint &&
                Field<Frame>(widget, "frame").Mode != Screen.Landed, "background reset without repaint");
        Click(MenuGlyph.Show, Voice.Pick("위젯 표시", "Show widget"));
        Require(widget.Visible && widget.Bounds == position && widget.Handle == handle && tray.Text == "ResetCast" &&
                Field<Frame>(widget, "frame").Mode == Screen.Landed, "show latest state in place");
        Click(MenuGlyph.Hide, hide);
        typeof(NotifyIcon).GetMethod("OnMouseClick", flags).Invoke(tray,
            new object[] { new MouseEventArgs(MouseButtons.Left, 1, 0, 0, 0) });
        Require(widget.Visible && widget.Bounds == position && widget.Handle == handle, "tray click");
        Click(MenuGlyph.Hide, hide);
        Click(MenuGlyph.Exit, Voice.Pick("종료", "Exit"));
    }
}
