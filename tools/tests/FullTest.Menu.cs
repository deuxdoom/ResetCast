using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using ResetCast.Tv;
using ResetCast.Updates;
using MenuGlyph = ResetCast.Tv.MenuGlyph;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern IntPtr SendMessage(IntPtr hwnd, int message, IntPtr w, IntPtr l);

    private static void MenuChecks()
    {
        var app = typeof(TvWindow).Assembly;
        using var icon = Icon.ExtractAssociatedIcon(app.Location);
        using var license = app.GetManifestResourceStream("Fluent.MIT");
        Require(license?.Length > 1000, "menu icon license");
        using var sheet = new Bitmap(typeof(TvWindow), "Menu.png");
        Require(sheet.Height == 32 && sheet.Width == Enum.GetValues(typeof(MenuGlyph)).Length * 32, "menu sprites");
        using var menu = new WidgetMenu();
        foreach (var area in new[] { new Rectangle(-1920, 0, 1920, 1040), new Rectangle(3840, 1520, 960, 640) })
            foreach (int x in new[] { area.Left - 1, area.Right - 10 })
                foreach (int y in new[] { area.Top - 50, area.Bottom - 5 })
                {
                    var bounds = new Rectangle(x, y, 280, 570);
                    bounds.Location = WidgetMenu.Fit(bounds, area);
                    Require(area.Contains(bounds), "menu stays on source monitor");
                }
        menu.Renderer = new MenuSkin(menu, icon);
        menu.Items.Entry("RESETCAST").Enabled = false;
        foreach (MenuGlyph glyph in Enum.GetValues(typeof(MenuGlyph)))
        {
            int pixels = 0;
            for (int x = 0; x < 32; x++)
                for (int y = 0; y < 32; y++)
                    if (sheet.GetPixel(32 * (int)glyph + x, y).A > 0) pixels++;
            Require(pixels > 30 && pixels < 900, "transparent icon " + glyph);
            menu.Items.Entry(glyph.ToString(), glyph: glyph).Checked = glyph == MenuGlyph.Sound;
        }
        menu.Items.Entry(Voice.Pick("알림 설정", "Notifications")).DropDownItems.Entry("70%").Checked = true;
        menu.Size = menu.GetPreferredSize(Size.Empty);
        menu.PerformLayout();
        using var tile = new Bitmap(menu.Width, menu.Height);
        menu.DrawToBitmap(tile, new Rectangle(Point.Empty, menu.Size));
        Require(tile.GetPixel(1, 2).B > tile.GetPixel(1, 2).R, "TV menu palette");

        const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
        using var info = new UpdateWindow(null, icon);
        var type = info.GetType();
        var hits = (RectangleF[])type.GetField("hits", flags).GetValue(info);
        foreach (int dpi in new[] { 96, 120, 144, 168, 192, 240, 288 })
        {
            float n = dpi / 96f;
            using var bitmap = new Bitmap((int)(380 * n), (int)(268 * n));
            bitmap.SetResolution(dpi, dpi);
            using var g = Graphics.FromImage(bitmap);
            g.ScaleTransform(n, n);
            info.Set(5, -1);
            info.Draw(g);
            Require(!hits[0].IsEmpty && !hits[1].IsEmpty && !hits[2].IsEmpty &&
                !hits[0].IntersectsWith(hits[1]) && hits[2].Bottom < hits[1].Top, "About actions");
            Require(hits[2].Width < 80 && hits[2].Height < 22, "GitHub link scaled twice");
            foreach (var field in new[] { "font", "small", "bold" })
            {
                var face = (Font)type.GetField(field, flags).GetValue(info);
                Require(face.Unit == GraphicsUnit.Pixel && face.GetHeight(g) <= 20, "dialog text scale " + field);
            }
            info.Set(0, -1);
            info.Draw(g);
            Require(hits[1].IsEmpty && hits[2].IsEmpty, "scan hides About actions");
        }
        var hwnd = info.Handle;
        var original = info.Bounds;
        var pt = new IntPtr((info.Top + 50) << 16 | ((info.Left + 50) & 65535));
        var hit = SendMessage(hwnd, 0x84, IntPtr.Zero, pt); // WM_NCHITTEST
        Require(hit == (IntPtr)2, "dialog remains draggable");
        foreach (int phase in new[] { 5, 0, 2, 4 })
        {
            info.Set(phase, -1);
            SendMessage(hwnd, 0xa3, hit, pt);
            Require(info.WindowState == FormWindowState.Normal && info.Bounds == original, "dialog double click");
        }
        Require(Release.Repository == "https://github.com/deuxdoom/ResetCast", "GitHub project");
    }
}
