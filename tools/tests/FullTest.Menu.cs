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
    private static void MenuChecks()
    {
        var app = typeof(TvWindow).Assembly;
        using var icon = Icon.ExtractAssociatedIcon(app.Location);
        using var license = app.GetManifestResourceStream("Fluent.MIT");
        Require(license?.Length > 1000, "menu icon license");
        using var sheet = new Bitmap(typeof(TvWindow), "Menu.png");
        Require(sheet.Height == 32 && sheet.Width == Enum.GetValues(typeof(MenuGlyph)).Length * 32, "menu sprites");
        using var menu = new ContextMenuStrip();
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
        foreach (int n in new[] { 1, 2 })
        {
            using var bitmap = new Bitmap(380 * n, 268 * n);
            using var g = Graphics.FromImage(bitmap);
            g.ScaleTransform(n, n);
            info.Set(5, -1);
            info.Draw(g);
            Require(!hits[0].IsEmpty && !hits[1].IsEmpty && !hits[2].IsEmpty &&
                !hits[0].IntersectsWith(hits[1]) && hits[2].Bottom < hits[1].Top, "About actions");
            info.Set(0, -1);
            info.Draw(g);
            Require(hits[1].IsEmpty && hits[2].IsEmpty, "scan hides About actions");
        }
        Require(Release.Repository == "https://github.com/deuxdoom/ResetCast", "GitHub project");
    }
}
