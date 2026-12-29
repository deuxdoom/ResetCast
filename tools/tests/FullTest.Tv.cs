using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using ResetCast.Tv;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    // 실제 위젯 코드로 같은 표본을 렌더링합니다. 네트워크·개인 계정·Windows 알림은 사용하지 않습니다.
    private static void Television(string preview, bool korean)
    {
        InitialPlacement();
        var prior = CultureInfo.CurrentUICulture;
        try
        {
            foreach (var locale in new[] { "ko-KR", "en-US", "fr-FR" })
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
                Require(Voice.Ko == (locale == "ko-KR"), "OS language");
                Require(Voice.Landed(false).Contains(Voice.Ko ? "확정" : "landed"), "alert language");
                if (locale == "fr-FR") continue;
                MenuChecks();
                DrawSamples(korean == Voice.Ko ? preview : null);
            }
        }
        finally { CultureInfo.CurrentUICulture = prior; }
    }

    private static void InitialPlacement()
    {
        Require(TvWindow.InitialLocation(new Rectangle(0, 0, 3832, 2145), new Size(360, 300))
            == new Point(3280, 1695), "first launch matches screenshot");
        foreach (var area in new[] {
            new Rectangle(0, 0, 3840, 2160), new Rectangle(0, 0, 3840, 2088),
            new Rectangle(0, 0, 1920, 1032), new Rectangle(0, 0, 1872, 1080),
            new Rectangle(48, 0, 1872, 1080), new Rectangle(0, 48, 1920, 1032),
            new Rectangle(-1920, -160, 1920, 1080), new Rectangle(3840, 1520, 960, 640),
            new Rectangle(0, 0, 800, 560), new Rectangle(0, 0, 1080, 1920) })
        foreach (int dpi in new[] { 96, 120, 144, 168, 192, 240, 288, 384 })
        foreach (int percent in new[] { 75, 100, 150 })
        {
            float ratio = TvWindow.FitScale(dpi, percent, area.Size);
            var size = new Size((int)System.Math.Round(240 * ratio), (int)System.Math.Round(200 * ratio));
            var bounds = new Rectangle(TvWindow.InitialLocation(area, size), size);
            Require(area.Contains(bounds), "first launch outside work area");
            Require(area.Right - bounds.Right == System.Math.Min(area.Width - size.Width, System.Math.Round(area.Width * .05))
                && area.Bottom - bounds.Bottom == System.Math.Min(area.Height - size.Height, System.Math.Round(area.Height * .07)),
                "taskbar and DPI margins");
        }
    }

    private static Frame[] Samples()
    {
        Frame Sample(Screen mode, string head, string big, string foot, double value, int global = Renderer.Cyan,
                     string when = null) =>
            new Frame { Mode = mode, Head = head, Big = big, Foot = foot, Fraction = value, Global = global,
                When = when, Zone = when == null ? null : "KST",
                Five = mode == Screen.Refill ? Renderer.Mint : mode == Screen.OnAir ? 0 : Renderer.Cyan,
                Week = mode == Screen.Landed ? Renderer.Mint : Renderer.Cyan };
        return new[]
        {
            Sample(Screen.OnAir, "LOADING...", "27%", Voice.Pick("주간 리셋까지 5일 2시간", "WEEKLY RESET IN 5D 2H"), .27),
            Sample(Screen.Forecast, "FORECAST 24H", "72%", Notify.Source, .72),
            Sample(Screen.Watch, "WATCH ENDS", Voice.Pick("30시간 39분", "30H 39M"), Notify.Source, .01,
                Renderer.Amber, Voice.Pick("12월 30일 16:59", "DEC 30 16:59")),
            Sample(Screen.Landed, "RESET LANDED!", "100%", Voice.Pick("주간 사용량 감소", "WEEKLY USAGE DOWN"), 1,
                Renderer.Mint, Voice.Pick("12월 30일 13:42", "DEC 30 13:42")),
            Sample(Screen.Refill, "5H REFILLED", "100%", Voice.Pick("다음 리셋 예정", "NEXT RESET"), 1,
                when: Voice.Pick("12월 30일 18:42", "DEC 30 18:42")),
            new Frame { Mode = Screen.NoSignal, Head = "NO SIGNAL", Foot = Voice.Pick("데이터 대기 중", "WAITING FOR DATA") }
        };
    }

    private static void DrawSamples(string preview)
    {
        var frames = Samples();
        foreach (float scale in new[] { .75f, 1, 1.5f, 2.25f })
        {
            using var tv = new Renderer(scale);
            void TestTitle(string head)
            {
                string title = Renderer.Header(head);
                Require(title != null, "missing title");
                foreach (char c in title)
                    Require(c <= 127 || ScreenGlyphs.Characters.IndexOf(c) >= 0, "missing glyph");
            }
            foreach (var f in frames)
            {
                TestTitle(f.Head);
                foreach (char c in f.Big + f.Foot + f.When)
                    Require(c <= 127 || ScreenGlyphs.Characters.IndexOf(c) >= 0, "missing footer glyph");
            }
            foreach (string head in new[] { "ON AIR", "LOADING.", "LOADING..", "5H LEFT", "WEEKLY LEFT", "WEEKLY REFILL" })
                TestTitle(head);
            var image = tv.Image;
            Require(image.Width == 240 * scale && image.Height == 200 * scale, "scaled TV");
            using var sheet = new Bitmap(image.Width * 3, image.Height * 2);
            using var g = Graphics.FromImage(sheet);
            g.Clear(Color.FromArgb(247, 217, 181));
            for (int i = 0; i < frames.Length; i++)
            {
                tv.Draw(frames[i], .6, .3);
                tv.Draw(frames[i]);
                Require(image.GetPixel(0, 0).A == 0 && image.GetPixel(image.Width/2, image.Height/2).A == 255, "alpha");
                var shadow = image.GetPixel(image.Width / 2, (int)(191 * scale));
                var fade = image.GetPixel(image.Width / 2, (int)(196 * scale));
                Require(shadow.R == 0 && shadow.G == 0 && shadow.B == 0 && shadow.A is > 35 and <= 60 &&
                        fade.A > 0 && fade.A < shadow.A, "soft neutral shadow");
                g.DrawImageUnscaled(image, i%3 * image.Width, i/3 * image.Height);
            }
            if (scale == 1.5f && preview != null) sheet.Save(preview, ImageFormat.Png);
        }
        Require(TvWindow.Error(429) == "429" && TvWindow.Error(500) == "5XX" && TvWindow.Error(0) == "NET", "badges");
    }
}
