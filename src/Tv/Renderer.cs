using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ResetCast.Tv;

internal struct Frame
{
    internal Screen Mode;
    internal string Head, Big, Foot, Badge, When, Zone;
    internal double Fraction;
    internal int Global, Five, Week;
    internal int Act, Age;
    internal Sources.Sky? Sky;
    internal bool Blink, Hover;
}

internal sealed partial class Renderer : IDisposable
{
    internal const int Cyan = 0x5fe3ff, Mint = 0x45f0a2, Amber = 0xffb23e, Gray = 0x8a94a6;
    internal const int Ink = 0x13233b, White = 0xf2f7ff;
    private readonly Bitmap body;
    private readonly Surface display;
    private readonly Graphics g;
    private readonly SolidBrush fill = new SolidBrush(Color.Black);
    private readonly float scale;

    internal Bitmap Image => display.Image;
    internal bool Present(IntPtr window) => display.Present(window);

    internal Renderer(float scale)
    {
        this.scale = scale;
        int w = (int)Math.Round(240 * scale), h = (int)Math.Round(200 * scale);
        try
        {
            body = new Bitmap(w, h, PixelFormat.Format32bppPArgb);
            using (g = Graphics.FromImage(body))
            {
                g.ScaleTransform(scale, scale);
                Cabinet();
            }
            display = new Surface(w, h);
            g = Graphics.FromImage(display.Image);
        }
        catch { Dispose(); throw; }
    }

    private static Color Tint(int rgb, int alpha = 255) => Color.FromArgb((alpha << 24) | rgb);
    private Brush Brush(int rgb, int alpha = 255)
    {
        fill.Color = Tint(rgb, alpha);
        return fill;
    }

    private void Box(Brush brush, float x, float y, float w, float h, float r, float stroke = 0)
    {
        float d = r * 2;
        using var path = new GraphicsPath();
        path.AddArc(x, y, d, d, 180, 90);
        path.AddArc(x+w-d, y, d, d, 270, 90);
        path.AddArc(x+w-d, y+h-d, d, d, 0, 90);
        path.AddArc(x, y+h-d, d, d, 90, 90);
        path.CloseFigure();
        if (stroke == 0) g.FillPath(brush, path);
        else
        {
            using var pen = new Pen(brush, stroke);
            g.DrawPath(pen, path);
        }
    }

    private static PathGradientBrush Glow(RectangleF rect, Color center, Color edge)
    {
        using var path = new GraphicsPath();
        path.AddEllipse(rect);
        return new PathGradientBrush(path) { CenterColor = center, SurroundColors = new[] { edge } };
    }

    private void Cabinet()
    {
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var shadow = new RectangleF(16, 183, 208, 16);
        using (var dark = Glow(shadow, Tint(0, 56), Tint(0, 0))) g.FillEllipse(dark, shadow);
        Box(Brush(Ink), 38, 166, 42, 22, 5);
        Box(fill, 160, 166, 42, 22, 5);
        using var blue = new LinearGradientBrush(new Point(0, 4), new Point(0, 176), Tint(0x7db5f0), Tint(0x3570c2))
        {
            InterpolationColors = new ColorBlend
            {
                Positions = new[] { 0f, .45f, 1f }, Colors = new[] { Tint(0x7db5f0), Tint(0x4c8ddb), Tint(0x3570c2) }
            }
        };
        Box(blue, 6, 4, 228, 172, 30);
        Box(Brush(0xffffff, 89), 7.5f, 5.5f, 225, 169, 28.5f, 1.5f);
        using var rim = new LinearGradientBrush(new Point(0, 14), new Point(0, 146), Tint(0xdce6f0), Tint(0x7f93aa));
        Box(rim, 18, 14, 204, 132, 21);
        Box(Brush(0x1b2433), 21, 17, 198, 126, 19);
        using var glass = Glow(new RectangleF(-9, -4, 258, 157), Tint(0x132634), Tint(0x0a1018));
        Box(glass, 28, 24, 184, 112, 13);
        for (int i = 0; i < 7; i++) Box(Brush(Ink), 34 + i * 6, 152, 3, 16, 1.5f);
        Text("RESETCAST", 155.5f, 1.4f, White, false);
        g.FillEllipse(Brush(0xf4f1ec), 194.5f, 148.5f, 23, 23);
        using var power = Glow(new RectangleF(195, 148, 20, 21), Tint(0xff9a66), Tint(0xd9481a));
        g.FillEllipse(power, 197.5f, 151.5f, 17, 17);
    }

    private void Text(string value, float y, float cell, int color, bool glow = true, int space = 6)
    {
        if (string.IsNullOrEmpty(value)) return;
        if (Voice.Ko)
        {
            if (cell == 2) value = Header(value) ?? value;
            foreach (char c in value)
                if (c > 127 && c != '°')
                {
                    Hangul(value, y, cell, color, glow, space);
                    return;
                }
        }
        float start = 120 - TextWidth(value, space) * cell / 2;
        if (cell == 1) start = (float)Math.Round(start);
        for (int offset = glow ? (cell == 1 ? 1 : 2) : 0; offset >= 0; offset--)
        {
            Brush(color, offset == 2 ? 18 : offset == 1 ? 77 : 255);
            float extra = offset == 2 ? 2 : 0;
            float x = start + offset - 2*extra;
            foreach (char ch in value)
            {
                if (ch == ' ') { x += space * cell; continue; }
                var glyph = PixelFont.Offset(ch);
                for (int row = 0; row < 7; row++)
                    for (int col = 0; col < 5; col++)
                        if ((PixelFont.Rows[glyph + row] & (16 >> col)) != 0)
                            g.FillRectangle(fill, x + col * cell, y + row * cell + offset - 2*extra,
                                            cell + 2*extra, cell + 2*extra);
                x += cell * 6;
            }
        }
    }

    internal void Draw(Frame f, double boot = 1, double landed = 1, Frame from = default, double turn = 1)
    {
        int lift = (int)Math.Round(scale * ((f.Hover ? 1 : 0) + Math.Sin(Math.PI * landed) * 3));
        g.ResetTransform();
        g.PixelOffsetMode = PixelOffsetMode.Default;
        g.CompositingMode = CompositingMode.SourceCopy;
        g.DrawImageUnscaled(body, 0, -lift);
        if (lift != 0) g.FillRectangle(Brush(0, 0), 0, body.Height - lift, body.Width, lift);
        g.CompositingMode = CompositingMode.SourceOver;
        g.TranslateTransform(0, -lift);
        g.ScaleTransform(scale, scale);
        g.PixelOffsetMode = PixelOffsetMode.Half;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        void Led(int x, int color) => g.FillEllipse(Brush(color == 0 ? Ink : color), x - 2.2f, 157.8f, 4.4f, 4.4f);
        Led(168, f.Global);
        Led(176, f.Five);
        Led(184, f.Week);
        if (boot < 1)
        {
            Box(Brush(0x0a1018), 28, 24, 184, 112, 13);
            float h = (float)Math.Max(1, 112 * boot * boot);
            g.SetClip(new RectangleF(28, 80-h/2, 184, h));
            g.FillRectangle(Brush(Cyan, (int)(235 * (1 - boot))), 34, 80-h/2, 172, h);
        }
        int accent = f.Mode switch
        {
            Screen.Landed or Screen.Refill => Mint, Screen.Watch => Amber, Screen.NoSignal => Gray, _ => Cyan
        };
        if (turn < 1)
        {
            float distance = (float)Math.Round(104 * turn * turn * (3 - 2 * turn));
            Roll(from, -distance, 28, 104 - distance);
            Roll(f, 104 - distance, 132 - distance, distance);
            if (distance > 2 && distance < 102)
                g.FillRectangle(Brush(Cyan, 76), 34, 131 - distance, 172, 1);
        }
        else if (f.Mode == Screen.NoSignal)
        {
            Static(f);
            Text(f.Foot, 116, 1, accent);
        }
        else
        {
            Content(f, accent, landed);
            if (f.Mode == Screen.Watch) Box(Brush(Amber, f.Blink ? 70 : 230), 30, 26, 180, 108, 11, 2);
            if (f.Mode == Screen.Landed)
            {
                void Star(int x, int y)
                {
                    g.FillRectangle(Brush(Mint), x, y+3, 7, 1);
                    g.FillRectangle(fill, x+3, y, 1, 7);
                }
                Star(42,54); Star(192,60);
                Star(50, f.When == null ? 86 : 73); Star(184, f.When == null ? 88 : 74);
                if (landed < 1)
                    Box(Brush(White, (int)(96 * Math.Pow(Math.Sin(3*Math.PI*landed), 6))), 28, 24, 184, 112, 13);
            }
        }
        if (!string.IsNullOrEmpty(f.Badge))
        {
            Box(Brush(0xff5a5f), 182, 25, 23, 10, 4);
            g.TranslateTransform(73, -89);
            Text(f.Badge, 116, 1, Ink, false);
            g.TranslateTransform(-73, 89);
        }
        Brush(0, 71);
        for (int y = 27; y < 135; y += 3)
        {
            int inset = y < 32 || y > 129 ? 6 : 0;
            g.FillRectangle(fill, 28 + inset, y, 184 - 2*inset, 1);
        }
        g.FillPolygon(Brush(White, 11), new[] { new Point(38,28), new Point(139,28), new Point(93,67), new Point(34,67) });
        g.ResetClip();
        g.Flush();
    }

    private void Roll(Frame f, float offset, float top, float height)
    {
        if (height <= 0) return;
        var state = g.Save();
        g.SetClip(new RectangleF(30, top, 180, height), CombineMode.Intersect);
        g.TranslateTransform(0, offset);
        Content(f, Cyan, 1);
        g.Restore(state);
    }

    private void Content(Frame f, int accent, double landed)
    {
        if (f.Mode == Screen.Clock) { Clock(f); return; }
        bool dated = f.When != null;
        if (f.Act != 0) Expression(f.Act, f.Age);
        else if (dated)
        {
            string title = (Voice.Ko ? Header(f.Head) ?? f.Head : f.Head) + " " + f.Zone;
            float heading = Math.Min(2, 166f / TextWidth(title));
            Text(title, 40 - 3.5f * heading, heading, accent);
            float size = Math.Min(4, 166f / TextWidth(f.Big));
            Text(f.Big, 66 - 3.5f * size, size, f.Mode == Screen.Watch ? 0xffe3b0 : White);
        }
        else
        {
            Text(f.Head, 34, 2, accent);
            Text(f.Big, 54, f.Big?.Length > 5 ? 4 : 5, accent == Amber ? 0xffe3b0 : accent == Mint ? 0xf0fff8 : White);
        }
        int top = dated ? 84 : 97, height = dated ? 8 : 11;
        Box(Brush(accent, 36), 40, top, 160, height, 2, 5);
        Box(Brush(accent), 40, top, 160, height, 2, 1.2f);
        int on = (int)Math.Round(f.Fraction * Math.Min(1, landed * 1.5) * 26);
        for (int i = 0; i < 26; i++)
            g.FillRectangle(Brush(i < on ? accent : 0x0f2a3a), 42 + 6*i, top + 2, 5, height - 4);
        if (dated) Text(f.When, 99, 1.5f, White, false, space: 4);
        Text(f.Foot, dated ? 118 : 116, 1, accent);
    }

    private void Static(Frame f)
    {
        var random = new Random(7);
        for (int y = 28; y < 132; y += 4)
            for (int x = 32; x < 208; x += 4)
                if (random.Next(100) < 55) g.FillRectangle(Brush(Gray, random.Next(35, 200)), x, y, 3, 3);
        Box(Brush(0x0a1018), 54, 62, 132, 30, 3);
        Box(fill, 50, 113, 140, 13, 2);
        Text(f.Head, 70, 2, White, false);
    }

    public void Dispose()
    {
        ReleasePet();
        g?.Dispose();
        display?.Dispose();
        body?.Dispose();
        fill.Dispose();
    }
}
