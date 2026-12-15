using System;
using System.Drawing;
using System.Windows.Forms;

namespace ResetCast.Tv;

// brand/menu-icons.svg의 왼쪽부터 한 칸씩 대응합니다.
internal enum MenuGlyph { Refresh, Size, Pin, Pet, Sound, Alerts, Rotate, Play, Clock, Startup, Web, Package, Info, Exit, Hide, Show }

internal static class MenuItems
{
    internal static ToolStripMenuItem Entry(this ToolStripItemCollection items, string name, EventHandler click = null,
                                            MenuGlyph? glyph = null)
    {
        var item = new ToolStripMenuItem(name, null, click) { Padding = new Padding(0, 4, 0, 4), Tag = glyph };
        items.Add(item);
        return item;
    }
}

// 메뉴 동작과 키보드 탐색은 Windows Forms에 맡기고, TV 화면과 같은 색으로 그립니다.
internal sealed class MenuSkin : ToolStripRenderer
{
    private readonly ToolStripMenuItem title;
    private readonly Bitmap icons = new Bitmap(typeof(MenuSkin), "Menu.png");
    private static Color Ink(int rgb) => Color.FromArgb(rgb | (255 << 24));

    internal MenuSkin(ContextMenuStrip menu, Icon icon)
    {
        var font = new Font(Voice.Pick("Malgun Gothic", "Segoe UI"), 9.5f);
        menu.Font = font;
        var logo = icon.ToBitmap();
        title = menu.Items.Entry("RESETCAST");
        title.Enabled = false;
        title.Padding = new Padding(0, 8, 0, 8);
        title.Image = logo;
        // net48의 기본 이미지 열은 아이콘 16px과 고정 여백 16px입니다. 열 전체를 메뉴 DPI에 맞춥니다.
        menu.Opening += delegate
        {
            int dpi = Surface.GetDpiForWindow(menu.Handle);
            menu.ImageScalingSize = new Size(Math.Max(16, 32 * dpi / 96 - 16), 16);
        };
        menu.Disposed += delegate { logo.Dispose(); icons.Dispose(); font.Dispose(); };
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) =>
        e.Graphics.Clear(Ink(0x101d30));

    protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
    {
        using var pen = new Pen(Ink(0x4c8ddb));
        e.Graphics.DrawRectangle(pen, 0, 0, e.ToolStrip.Width - 1, e.ToolStrip.Height - 1);
    }

    protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
    {
        using var pen = new Pen(Ink(0x273e59));
        int y = e.Item.Height / 2;
        e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
    }

    protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
    {
        if (e.Item.Selected && e.Item.Enabled)
        {
            using var brush = new SolidBrush(Ink(0x23476d));
            e.Graphics.FillRectangle(brush, 3, 0, e.Item.Width - 6, e.Item.Height);
            brush.Color = Ink(Renderer.Cyan);
            e.Graphics.FillRectangle(brush, 3, 0, 3, e.Item.Height);
        }
        if (e.Item.Tag is MenuGlyph glyph)
        {
            int size = Math.Min((int)Math.Round(e.Graphics.DpiX / 6), e.ToolStrip.Padding.Left / 2);
            var box = new Rectangle(size * 9 / 16, (e.Item.Height - size) / 2, size, size);
            var before = e.Graphics.PixelOffsetMode;
            e.Graphics.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.Half;
            e.Graphics.DrawImage(icons, box, 32 * (int)glyph, 0, 32, 32, GraphicsUnit.Pixel);
            e.Graphics.PixelOffsetMode = before;
        }
    }

    // 왼쪽 여백 9 + 로고 18 + 간격 7 + 픽셀 글자 106 + 간격 8 + 상태 점 영역 18.
    private static float TitleScale(Graphics g, ToolStripItem item) => Math.Min(g.DpiX / 96, item.Width / 166f);

    protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
    {
        if (e.Item != title) { base.OnRenderItemImage(e); return; }
        int size = (int)(18 * TitleScale(e.Graphics, e.Item));
        e.Graphics.DrawImage(e.Image, size / 2, (e.Item.Height - size) / 2, size, size);
    }

    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if (e.Item == title)
        {
            float scale = TitleScale(e.Graphics, e.Item);
            int mid = e.Item.Height / 2, size = (int)(18 * scale);
            using var ink = new SolidBrush(Ink(Renderer.Cyan));
            Updates.UpdateWindow.Lettering(e.Graphics, ink, e.Text, 34 * scale, mid - 7 * scale, 2 * scale);
            ink.Color = Ink(0xf2642d);
            e.Graphics.FillEllipse(ink, e.Item.Width - size, mid - size / 5, size * .4f, size * .4f);
            return;
        }
        var rect = e.TextRectangle;
        rect.Y = 0;
        rect.Height = e.Item.Height;
        e.TextRectangle = rect;
        e.TextFormat |= TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
        e.TextColor = Ink(!e.Item.Enabled ? 0x8799ae : e.Item.Selected ? Renderer.Cyan : Renderer.White);
        base.OnRenderItemText(e);
    }

    protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
    {
        var r = e.ImageRectangle;
        int side = Math.Min(r.Width, r.Height);
        using var pen = new Pen(Ink(Renderer.Mint), Math.Max(2, side / 7));
        int x = r.Left + side / 2, y = e.Item.Height / 2, d = side / 4;
        if (e.Item.Tag is MenuGlyph) x = e.Item.Width - side;
        e.Graphics.DrawLine(pen, x - d, y, x - 1, y + d);
        e.Graphics.DrawLine(pen, x - 1, y + d, x + d + 1, y - d);
    }

    protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
    {
        e.ArrowColor = Ink(Renderer.Cyan);
        if (e.Item is ToolStripMenuItem item && item.DropDownDirection == ToolStripDropDownDirection.Left)
            e.Direction = ArrowDirection.Left;
        base.OnRenderArrow(e);
    }
}
