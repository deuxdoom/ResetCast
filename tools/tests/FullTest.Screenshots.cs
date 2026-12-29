using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using ResetCast.Sources;
using ResetCast.Tv;
using ResetCast.Updates;
using Forms = System.Windows.Forms;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    // --screenshots <저장소 루트>로 한영 README, 웹사이트 및 체험용 예시를 함께 갱신합니다.
    private static void Screenshots(string root)
    {
        var brand = Directory.CreateDirectory(Path.Combine(root, "brand")).FullName;
        var images = Directory.CreateDirectory(Path.Combine(root, "docs", "img")).FullName;
        var prior = CultureInfo.CurrentUICulture;
        try
        {
            UpdateImages(brand);
            WebAssets(Path.Combine(root, "docs", "preview"));
            foreach (var locale in new[] { "en-US", "ko-KR" })
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
                string suffix = Voice.Ko ? "-ko.png" : ".png";
                File.Copy(Path.Combine(brand, "update" + suffix), Path.Combine(images, "update" + suffix), true);
                DrawSamples(Path.Combine(brand, "widget" + suffix));
                using var tv = new Renderer(2);
                foreach (var frame in Samples())
                {
                    tv.Draw(frame);
                    string key = frame.Mode.ToString().ToLowerInvariant();
                    tv.Image.Save(Path.Combine(images, "tv-" + key + suffix), ImageFormat.Png);
                }
                Channels(tv, Path.Combine(images, "channels" + suffix));
                Controls(brand, suffix);
            }
        }
        finally { CultureInfo.CurrentUICulture = prior; }
    }

    private static void Channels(Renderer tv, string path)
    {
        var time = new DateTimeOffset(2026, 12, 14, 14, 25, 0, TimeSpan.FromHours(9));
        var weather = Weather.Read("{\"current\":{\"time\":" + time.ToUnixTimeSeconds() +
            ",\"temperature_2m\":6,\"weather_code\":2,\"is_day\":1}}", time);
        Require(weather?.Icon == Sky.Partly, "clock sample");
        var frame = new Frame
        {
            Mode = Screen.OnAir, Head = "5H LEFT", Big = "68%", Fraction = .68,
            Foot = Voice.Pick("주간 47%  다음 리셋", "WEEK 47% LEFT  NEXT RESET"),
            When = Voice.Pick("12월 14일 17:50", "DEC 14 17:50"), Zone = "KST",
            Global = Renderer.Cyan, Five = Renderer.Cyan, Week = Renderer.Cyan
        };
        using var row = new Bitmap(tv.Image.Width * 3, tv.Image.Height);
        using var g = Graphics.FromImage(row);
        tv.Draw(frame);
        g.DrawImageUnscaled(tv.Image, 0, 0);
        tv.DrawPet(frame, 3, 1);
        g.DrawImageUnscaled(tv.Image, tv.Image.Width, 0);
        tv.Draw(TvWindow.ClockFace(frame, time, weather, true, false));
        g.DrawImageUnscaled(tv.Image, 2 * tv.Image.Width, 0);
        row.Save(path, ImageFormat.Png);
    }

    private static void Controls(string brand, string suffix)
    {
        using var icon = new Icon(Path.Combine(FixtureDirectory(), "..", "..", "brand", "app.ico"), 32, 32);
        using var about = new UpdateWindow(null, icon);
        using var info = new Bitmap(760, 536);
        using (var g = Graphics.FromImage(info))
        {
            g.ScaleTransform(2, 2);
            about.Set(5, -1);
            about.Draw(g);
        }
        info.Save(Path.Combine(brand, "about" + suffix), ImageFormat.Png);

        using var picker = new CityPicker();
        _ = picker.Handle;
        foreach (Forms.Control child in picker.Controls) _ = child.Handle;
        picker.Arrange(192, new Rectangle(0, 0, 1920, 1080));
        string city = Voice.Pick("서울", "Seoul");
        var query = picker.Controls.OfType<Forms.TextBox>().Single();
        query.Text = city;
        picker.ShowResults(City.Results("{\"results\":[{\"name\":\"" + city +
            "\",\"country_code\":\"KR\",\"latitude\":37.57,\"longitude\":126.98}]}"), true);
        using var form = new Bitmap(picker.Width, picker.Height);
        picker.DrawToBitmap(form, new Rectangle(Point.Empty, picker.Size));
        var client = picker.RectangleToScreen(picker.ClientRectangle);
        client.Offset(-picker.Left, -picker.Top);
        using var content = form.Clone(client, PixelFormat.Format32bppArgb);
        // WM_PRINT는 숨겨진 단일 행 편집 컨트롤의 텍스트를 누락할 수 있습니다.
        using (var g = Graphics.FromImage(content))
            Forms.TextRenderer.DrawText(g, query.Text, query.Font, query.Bounds, query.ForeColor, query.BackColor,
                Forms.TextFormatFlags.NoPadding | Forms.TextFormatFlags.VerticalCenter | Forms.TextFormatFlags.SingleLine);
        content.Save(Path.Combine(brand, "city" + suffix), ImageFormat.Png);

        string dir = Path.Combine(Path.GetTempPath(), "ResetCast-" + Guid.NewGuid().ToString("N"));
        try
        {
            var settings = new Settings(dir, dir);
            settings.Config["UpdateCheck"] = "false";
            using var site = new ResetSite(settings);
            using var source = new PersonalSource(settings, () => site.Now);
            using var widget = new TvWindow(source, site, settings, icon);
            var menu = widget.ContextMenuStrip;
            typeof(Forms.ToolStripDropDown).GetMethod("OnOpening", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(menu, new object[] { new System.ComponentModel.CancelEventArgs() });
            menu.Size = menu.GetPreferredSize(Size.Empty);
            menu.PerformLayout();
            using var tile = new Bitmap(menu.Width, menu.Height);
            menu.DrawToBitmap(tile, new Rectangle(Point.Empty, menu.Size));
            tile.Save(Path.Combine(brand, "menu" + suffix), ImageFormat.Png);
        }
        finally { if (Directory.Exists(dir)) Directory.Delete(dir, true); }
    }
}
