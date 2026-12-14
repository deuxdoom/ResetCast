using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using ResetCast.Tv;
using static ResetCast.Voice;

namespace ResetCast.Updates;

// 업데이트 창을 TV 본체처럼 그립니다. 제목과 단계 이름은 TV 화면과 같은 픽셀 글꼴을 씁니다.
internal sealed partial class UpdateWindow
{
    private const int W = 380, H = 268;
    private static string Face => Ko ? "Malgun Gothic" : "Segoe UI";
    private static readonly StringFormat Center = new StringFormat
        { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
    private static readonly StringFormat Clip = new StringFormat(StringFormatFlags.NoWrap)
        { Trimming = StringTrimming.EllipsisCharacter };
    // 창 전체에 ScaleTransform을 적용하므로 글꼴에 화면 DPI를 한 번 더 곱하지 않습니다.
    private readonly Font font = new Font(Face, 12, GraphicsUnit.Pixel),
        small = new Font(Face, 11, GraphicsUnit.Pixel),
        bold = new Font(Face, 12, FontStyle.Bold, GraphicsUnit.Pixel);
    private readonly SolidBrush fill = new SolidBrush(Color.Black);
    private readonly RectangleF[] hits = new RectangleF[3];
    private Graphics g;
    private System.Collections.Generic.List<string> notes;

    private SolidBrush Brush(int rgb, int alpha = 255)
    {
        fill.Color = Color.FromArgb(alpha << 24 | rgb);
        return fill;
    }

    private void Box(Brush brush, float x, float y, float w, float h, float r, float stroke = 0)
    {
        using var path = new GraphicsPath();
        path.AddArc(x, y, 2*r, 2*r, 180, 90);
        path.AddArc(x + w - 2*r, y, 2*r, 2*r, 270, 90);
        path.AddArc(x + w - 2*r, y + h - 2*r, 2*r, 2*r, 0, 90);
        path.AddArc(x, y + h - 2*r, 2*r, 2*r, 90, 90);
        path.CloseFigure();
        if (stroke == 0) g.FillPath(brush, path);
        else using (var pen = new Pen(brush, stroke)) g.DrawPath(pen, path);
    }

    // TV 화면과 같은 5×7 글꼴입니다. 발광은 한 칸의 절반만큼 넓힌 반투명 사각형으로 표현합니다.
    private float Pixel(string text, float x, float y, float cell, int rgb, bool glow) =>
        Lettering(g, Brush(rgb), text, x, y, cell, glow);

    internal static float Lettering(Graphics g, SolidBrush fill, string text, float x, float y, float cell, bool glow = false)
    {
        float end = x;
        for (int pass = glow ? 1 : 0; pass >= 0; pass--)
        {
            fill.Color = Color.FromArgb(pass == 1 ? 45 : 255, fill.Color);
            float e = pass * cell / 2;
            end = x;
            foreach (char ch in text)
            {
                // 9×9 한글은 5×7 영문과 세로 중심이 맞도록 한 칸 위에서 시작합니다.
                int k = ScreenGlyphs.Characters.IndexOf(ch), width = k < 0 ? 5 : 9;
                int latin = k < 0 ? PixelFont.Offset(ch) : 0;
                for (int row = 0; row < (k < 0 ? 7 : 9); row++)
                {
                    int bits = k < 0 ? PixelFont.Rows[latin + row] : ScreenGlyphs.Row(k*9 + row);
                    for (int col = 0; col < width; col++)
                        if ((bits & 1 << (width - 1 - col)) != 0)
                            g.FillRectangle(fill, end + col*cell - e, y + (k < 0 ? row : row - 1)*cell - e,
                                            cell + 2*e, cell + 2*e);
                }
                end += (width + 1) * cell;
            }
        }
        return end;
    }

    private void Button(int index, string label, int rgb, float x)
    {
        var r = hits[index] = label == null ? RectangleF.Empty : new RectangleF(x, H - 42, index == 1 ? 132 : 88, 28);
        if (label == null) return;
        Box(Brush(rgb), r.X, r.Y, r.Width, r.Height, 14);
        Box(Brush(0xffffff, hover == index ? 70 : 40), r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2, 13, 1);
        g.DrawString(label, bold, Brush(0xffffff), r, Center);
    }

    internal void Draw(Graphics graphics)
    {
        g = graphics;
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        using (var blue = new LinearGradientBrush(new Point(0, 0), new Point(0, H),
                   Color.FromArgb(unchecked((int)0xff7db5f0)), Color.FromArgb(unchecked((int)0xff3570c2))))
            Box(blue, 1, 1, W - 2, H - 2, 26);
        Box(Brush(0xffffff, 90), 2.5f, 2.5f, W - 5, H - 5, 24.5f, 1.5f);
        Box(Brush(0xb9c6d5), 14, 14, W - 28, H - 62, 19);
        Box(Brush(0x1b2433), 17, 17, W - 34, H - 68, 16);
        Box(Brush(0x0a1018), 22, 22, W - 44, H - 78, 12);
        for (int y = 25; y < H - 58; y += 3) g.FillRectangle(Brush(0x5fe3ff, 8), 24, y, W - 48, 1);
        for (int i = 0; i < 6; i++) Box(Brush(0x13233b), 26 + i*6, H - 40, 3, 18, 1.5f);
        Pixel("RESETCAST", 68, H - 31.5f, 1, 0xf2f7ff, false);
        if (phase == Info)
        {
            g.DrawIcon(Icon, new Rectangle(35, 35, 50, 50));
            Pixel("RESETCAST", 97, 40, 3.5f, 0x5fe3ff, true);
            Pixel("V" + Release.Current.ToString(3), 98, 73, 1.5f, 0x45f0a2, false);
            g.DrawString(Pick("Codex 한도 리셋을 예보하는 작은 TV", "Your desktop TV for Codex reset forecasts"),
                bold, Brush(0xf2f7ff), new RectangleF(35, 95, W - 70, 22), Clip);
            g.DrawString(Pick("클릭하면 채널 전환 · 더블클릭하면 새로고침",
                "Click to switch channels · Double-click to refresh"),
                font, Brush(0xb9c6d5), new RectangleF(35, 120, W - 70, 21), Clip);
            g.DrawString(Pick("드래그로 이동 · 우클릭으로 설정", "Drag to move · Right-click for options"),
                font, Brush(0xb9c6d5), new RectangleF(35, 140, W - 70, 21), Clip);
            g.FillRectangle(Brush(0x273e59), 36, 167, W - 72, 1);
            g.DrawString("© 2026 deuxdoom   ·   MIT", small, Brush(0x8fa3bd), 35, 179);
            Link("GitHub ↗", 178);
            Button(0, Pick("닫기", "Close"), 0x13233b, W - 250);
            Button(1, Pick("업데이트 확인", "Check for updates"), 0xf2642d, W - 154);
            return;
        }

        bool failed = phase == Failed;
        int accent = failed ? 0xffb23e : 0x5fe3ff;
        Pixel(Captions.Title(phase), 36, 36, 2, phase == Latest ? 0x45f0a2 : accent, true);
        string badge = Captions.Badge;
        float span = -1;
        foreach (char ch in badge) span += ScreenGlyphs.Characters.IndexOf(ch) < 0 ? 6 : 10;
        Box(Brush(failed ? 0xffb23e : 0xf2642d), W - 50 - span, 34, span + 14, 17, 4);
        Pixel(badge, W - 43 - span, 39, 1, failed ? 0x13233b : 0xffffff, false);

        string now = Release.Current.ToString(3);
        if (release == null) Pixel("V" + now, 36, 62, 3, 0xf2f7ff, true);
        else Pixel(release.Version, Pixel(now + " > ", 36, 62, 3, 0x8a94a6, false), 62, 3, 0x45f0a2, true);

        g.DrawString(phase switch
        {
            Scan => Pick("GitHub에서 최신 릴리스를 확인하고 있습니다.", "Checking GitHub for the latest release."),
            Offer => Pick("새 버전이 나왔습니다. 업데이트하면 잠시 종료하고\n파일을 바꾼 뒤 다시 실행합니다.",
                          "A new version is out. Updating closes ResetCast, swaps the file and starts it again."),
            Latest => Pick("최신 버전을 사용하고 있습니다.", "You are on the latest version."),
            Busy => Pick("새 버전으로 다시 실행할 때까지 잠시 기다려 주세요.", "Hang on while ResetCast restarts on the new version."),
            _ => step switch
            {
                0 => Pick("새 버전을 받지 못했습니다.\n네트워크와 폴더 쓰기 권한을 확인하세요.",
                          "Download failed. Check your connection and write access to the app folder."),
                1 => Pick("받은 파일이 릴리스 정보와 달라 설치하지 않았습니다.", "The file did not match the release, so nothing changed."),
                2 => Pick("실행 파일을 바꾸지 못했습니다.\n폴더 쓰기 권한을 확인하세요.", "Could not replace the app. Check write access to its folder."),
                3 => Pick("새 버전이 시작되지 않아\n이전 버전으로 되돌렸습니다.", "The new version did not start, so the old one is back."),
                4 => Pick("자동 복구 실패. 이전 파일은 실행 폴더에\n.old로 남아 있습니다.", "Restore failed. The old file is beside the app with an .old suffix."),
                _ => Pick("릴리스 정보를 가져오지 못했습니다.\n잠시 후 다시 시도하세요.", "Could not reach GitHub. Try again later.")
            }
        }, font, Brush(0xc5d2e2), new RectangleF(36, 94, W - 72, 36));

        hits[2] = RectangleF.Empty;
        if (phase == Offer)
        {
            notes ??= release.Highlights(Ko);
            for (int i = 0; i < notes.Count; i++)
                g.DrawString("•  " + notes[i], small, Brush(0x8fa3bd), new RectangleF(36, 134 + i*16, W - 72, 16), Clip);
            Link(Pick("전체 변경 사항 보기 ›", "Full release notes ›"), H - 78);
        }
        else if (phase >= Busy && step >= 0)
        {
            int lit = step == 0 ? percent * 14 / 100 : 14 + Math.Min(3, step) * 2;
            for (int i = 0; i < 20; i++) Box(Brush(i < lit ? accent : 0x1b2433), 36 + i*15.45f, 140, 13, 10, 2);
            string[] names = Captions.Steps;
            for (int i = 0; i < names.Length; i++)
            {
                int color = i < Math.Min(3, step) ? 0x45f0a2 : i <= step ? accent : 0x3d4c63;
                Box(Brush(color), 36 + i*80, 164, 6, 6, 3);
                Pixel(names[i], 46 + i*80, 163.5f, 1, color, i == step);
            }
        }

        string primary = phase switch
        {
            Offer => Pick("지금 업데이트", "Update now"), Latest => Pick("확인", "OK"), Failed => Pick("직접 받기", "Download page"), _ => null
        };
        Button(1, primary, 0xf2642d, W - 154);
        Button(0, phase switch
        {
            Offer => Pick("나중에", "Later"), Latest => null, Busy => step == 0 ? Pick("취소", "Cancel") : null, _ => Pick("닫기", "Close")
        }, 0x13233b, primary == null ? W - 110 : W - 250);
    }

    private void Link(string label, float y)
    {
        var size = g.MeasureString(label, small);
        hits[2] = new RectangleF(W - 36 - size.Width, y, size.Width, size.Height);
        g.DrawString(label, small, Brush(hover == 2 ? 0xffffff : 0x5fe3ff), hits[2].Location);
    }
}
