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

    private static void DrawSamples(string preview)
    {
        Frame Sample(Screen mode, string head, string big, string foot, double value) =>
            new Frame { Mode = mode, Head = head, Big = big, Foot = foot, Fraction = value };
        Frame[] frames =
        {
            Sample(Screen.OnAir, "LOADING...", "27%", Voice.Pick("주간 리셋까지 5일 2시간", "WEEKLY RESET IN 5D 02H"), .27),
            Sample(Screen.Forecast, "FORECAST 24H", "72%", Notify.Source, .72),
            Sample(Screen.Watch, "! RESET WATCH", "02:14", Voice.Pick("예고 13:00-15:00", "WINDOW 13:00-15:00"), .55),
            Sample(Screen.Landed, "RESET LANDED!", "100%", Voice.Pick("주간 사용량 감소", "WEEKLY USAGE DOWN"), 1),
            Sample(Screen.Refill, "5H REFILLED", "100%", Voice.Pick("다음 리셋 18:42", "NEXT RESET 18:42"), 1),
            Sample(Screen.NoSignal, "NO SIGNAL", null, Voice.Pick("데이터 대기 중", "WAITING FOR DATA"), 0)
        };
        foreach (float scale in new[] { .75f, 1, 1.5f, 2.25f })
        {
            using var tv = new Renderer(scale);
            using var license = typeof(Renderer).Assembly.GetManifestResourceStream("Galmuri.OFL");
            Require(license != null && license.Length > 4000, "embedded font license");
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
                foreach (char c in f.Foot)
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
