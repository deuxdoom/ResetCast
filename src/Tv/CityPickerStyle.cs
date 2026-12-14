using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using ResetCast.Sources;
using Monitor = System.Windows.Forms.Screen;

namespace ResetCast.Tv;

internal sealed partial class CityPicker
{
    private static Color Tone(int rgb) => Color.FromArgb(rgb | (255 << 24));
    private static readonly Color Paper = Tone(0xfffdf9), Line = Tone(0xdec7aa), Blue = Tone(0x3064a7);
    private Font body, title;
    private Rectangle field, list;
    private float scale;
    private int Px(int n) => (int)Math.Round(n * scale);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        // Windows 11의 기본 제목 표시줄을 유지합니다. 지원하지 않는 환경에서는 기본 색을 사용합니다.
        int peach = ColorTranslator.ToWin32(Tone(0xf7d9b5)), navy = ColorTranslator.ToWin32(ForeColor);
        DwmSetWindowAttribute(Handle, 35, ref peach, 4);
        DwmSetWindowAttribute(Handle, 36, ref navy, 4);
        Arrange(Surface.GetDpiForWindow(Handle), Monitor.FromHandle(Handle).WorkingArea);
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        var area = Monitor.FromHandle(Owner?.Handle ?? Handle).WorkingArea;
        Location = new Point(area.Left + (area.Width - Width) / 2, area.Top + (area.Height - Height) / 2);
        query.Select();
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg != 0x2e0 || body == null) return; // WM_DPICHANGED
        var area = Monitor.FromHandle(Handle).WorkingArea;
        Arrange((int)((long)m.WParam & 65535), area);
        Location = WidgetMenu.Fit(Bounds, area);
    }

    // 글꼴과 좌표를 같은 비율로 한 번만 확대합니다. 문구가 바뀌면 필요한 줄 수를 다시 측정합니다.
    internal void Arrange(int dpi, Rectangle area)
    {
        SuspendLayout();
        scale = Math.Min(Math.Max(dpi, 96) / 96f, Math.Min(area.Width / 460f, area.Height / 410f));
        string face = Voice.Ko ? "Malgun Gothic" : "Segoe UI";
        // WinForms는 같은 크기의 Font를 다시 할당하면 기존 인스턴스를 계속 사용합니다.
        if (body?.Size != Px(13))
        {
            var old = body;
            Font = body = new Font(face, Px(13), GraphicsUnit.Pixel);
            old?.Dispose();
        }
        if (title?.Size != Px(17))
        {
            var old = title;
            heading.Font = title = new Font(face, Px(17), FontStyle.Bold, GraphicsUnit.Pixel);
            old?.Dispose();
        }
        int width = Px(436), pad = Px(20), gap = Px(10), span = width - 2 * pad;
        // Button.PreferredSize에는 이전 모니터의 너비가 남을 수 있어 현재 글꼴로 다시 잽니다.
        int button = Px(84);
        foreach (var action in new[] { find, ok, cancel })
            button = Math.Max(button, TextRenderer.MeasureText(action.Text, body).Width + Px(22));
        int row = Math.Max(Px(36), query.PreferredHeight + Px(12));
        int HeightOf(Label label, int room) => label.GetPreferredSize(new Size(room, 0)).Height + Px(2);

        int headingWidth = span - Px(50);
        heading.SetBounds(pad + Px(50), Px(14), headingWidth, Math.Max(Px(32), HeightOf(heading, headingWidth)));
        field = new Rectangle(pad, heading.Bottom + Px(13), span - button - gap, row);
        query.SetBounds(field.X + gap, field.Top + (row - query.PreferredHeight) / 2, field.Width - 2 * gap, query.PreferredHeight);
        find.SetBounds(width - pad - button, field.Y, button, row);
        list = new Rectangle(pad, field.Bottom + gap, span, Px(134));
        status.Bounds = results.Bounds = Rectangle.Inflate(list, -Px(4), -Px(4));
        results.Remeasure();
        note.SetBounds(pad, list.Bottom + gap, span, HeightOf(note, span));
        int y = note.Bottom + Px(14);
        int space = span - button * 2 - gap * 2;
        int footer = Math.Max(row, HeightOf(credit, space));
        credit.SetBounds(pad, y, space, footer);
        ok.SetBounds(width - pad - 2 * button - gap, y, button, footer);
        cancel.SetBounds(width - pad - button, y, button, footer);
        ClientSize = new Size(width, cancel.Bottom + pad);
        ResumeLayout();
        Invalidate(true);
    }

    private static void Round(Graphics g, Rectangle box, int radius, Color back, Color stroke, float weight = 1)
    {
        float d = radius * 2 - weight;
        float left = box.Left + weight / 2, top = box.Top + weight / 2;
        float right = box.Right - weight / 2 - d, bottom = box.Bottom - weight / 2 - d;
        using var path = new GraphicsPath();
        path.AddArc(left, top, d, d, 180, 90);
        path.AddArc(right, top, d, d, 270, 90);
        path.AddArc(right, bottom, d, d, 0, 90);
        path.AddArc(left, bottom, d, d, 90, 90);
        path.CloseFigure();
        using var brush = new SolidBrush(back);
        using var pen = new Pen(stroke, weight);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.FillPath(brush, path);
        g.DrawPath(pen, path);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (body == null) return;
        using var ink = new SolidBrush(Blue);
        int cell = Px(3);
        Renderer.WeatherIcon(e.Graphics, ink, Sky.Partly, field.X, heading.Top + heading.Height / 2 - cell * 5, cell, 0x78aee5);
        Round(e.Graphics, field, Px(8), Paper, query.Focused ? Blue : Line, query.Focused ? Px(2) : scale);
        Round(e.Graphics, list, Px(8), Paper, Line, scale);
    }

    private sealed class CityButton : Button
    {
        protected override void OnPaint(PaintEventArgs e)
        {
            bool plain = DialogResult == DialogResult.Cancel;
            bool over = Enabled && ClientRectangle.Contains(PointToClient(MousePosition));
            Color back = !Enabled ? Tone(0xefe2d1) : plain ? Tone(over ? 0xf7d9b5 : 0xfbe9d3) :
                over ? Tone(0x234f8b) : Blue;
            e.Graphics.Clear(Parent.BackColor);
            Round(e.Graphics, ClientRectangle, Height / 5, back, plain ? Line : back);
            Color text = !Enabled ? Tone(0x897866) : plain ? ForeColor : Color.White;
            TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, text,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);
            if (Focused && ShowFocusCues)
                ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(ClientRectangle, -5, -5), text, back);
        }
    }

    private sealed class CityList : ListBox
    {
        internal CityList()
        {
            DrawMode = DrawMode.OwnerDrawVariable;
            BorderStyle = BorderStyle.None;
            IntegralHeight = false;
        }

        internal void Remeasure()
        {
            if (Items.Count == 0) return;
            int index = SelectedIndex;
            RefreshItems();
            SelectedIndex = index;
            Reveal();
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            base.OnSelectedIndexChanged(e);
            Reveal();
        }

        private void Reveal()
        {
            if (SelectedIndex < 0 || !IsHandleCreated) return;
            var row = GetItemRectangle(SelectedIndex);
            if (row.Top < 0 || row.Bottom > ClientSize.Height) TopIndex = SelectedIndex;
        }

        private int PaddingX => Font.Height / 2;
        private int Room => Math.Max(1, Width - PaddingX * 2 - SystemInformation.VerticalScrollBarWidth);

        // 일부 WinForms 목록은 행 높이가 255를 넘으면 하위 8비트만 반영합니다.
        // 긴 이름만 줄바꿈 후 재측정하고, 보통 길이의 이름은 원래 글꼴을 유지합니다.
        private Font FitText(Graphics graphics, string text, out int height)
        {
            graphics.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
            int limit = Math.Min(255, Math.Max(1, ClientSize.Height));
            Font smaller = null;
            for (float size = Font.Size; ; size -= 1)
            {
                if (size < Font.Size) smaller = new Font(Font.FontFamily, size, GraphicsUnit.Pixel);
                float lines = graphics.MeasureString(text, smaller ?? Font, Room).Height;
                height = (int)Math.Ceiling(lines) + Font.Height / 2;
                if (height <= limit || size <= 9) return smaller;
                smaller?.Dispose();
            }
        }

        protected override void OnMeasureItem(MeasureItemEventArgs e)
        {
            if (e.Index < 0) return;
            using var smaller = FitText(e.Graphics, Items[e.Index].ToString(), out int height);
            e.ItemHeight = height;
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            using var brush = new SolidBrush(selected ? Tone(0xd4e7fa) : BackColor);
            e.Graphics.FillRectangle(brush, e.Bounds);
            brush.Color = ForeColor;
            int top = e.Bounds.Y + Font.Height / 4;
            int height = Math.Min(ClientSize.Height, e.Bounds.Bottom) - top;
            if (height <= 0) return;
            var bounds = new RectangleF(e.Bounds.X + PaddingX, top, Room, height);
            using var format = new StringFormat(StringFormatFlags.LineLimit);
            string text = Items[e.Index].ToString();
            using var smaller = FitText(e.Graphics, text, out _);
            e.Graphics.DrawString(text, smaller ?? Font, brush, bounds, format);
            e.DrawFocusRectangle();
        }
    }
}
