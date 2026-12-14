using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace ResetCast.Tv;

// TV와 내보낸 시트가 동일한 동작을 그립니다. 전체 시트는 저장 요청 때만 만듭니다.
internal static class Pet
{
    internal const float FaceAt = .7f;
    internal static readonly int[] Counts = { 6, 8, 8, 4, 5, 8, 6, 6, 6 };

    internal static Bitmap Sheet()
    {
        using var tv = new Renderer(1);
        var sheet = new Bitmap(1536, 1872, PixelFormat.Format32bppPArgb);
        try
        {
            using var g = Graphics.FromImage(sheet);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            for (int row = 0; row < Counts.Length; row++)
                for (int col = 0; col < Counts[row]; col++)
                {
                    int left = col * 192, top = row * 208;
                    var state = g.Save();
                    g.SetClip(new Rectangle(left, top, 192, 208));
                    g.TranslateTransform(left, top);
                    Draw(g, tv, row, col);
                    g.Restore(state);
                }
            return sheet;
        }
        catch { sheet.Dispose(); throw; }
    }

    internal static void Draw(Graphics g, Renderer tv, int row, int k, Frame? live = null, float reveal = 1)
    {
        int count = Counts[row];
        float phase = (float)Math.Sin(k * Math.PI * 2 / count);
        int direction = row == 1 ? 1 : row == 2 ? -1 : 0;
        bool running = direction != 0;
        float bounce = row switch
        {
            4 => new[] { -4, 15, 32, 15, -3 }[k],
            1 or 2 => 9 * Math.Abs(phase),
            _ => 2 * phase
        };
        int color = row switch { 4 => Renderer.Mint, 5 => 0xff6966, 6 => Renderer.Amber, _ => Renderer.Cyan };
        using var ink = new SolidBrush(Color.FromArgb(19, 35, 59));
        using var light = new SolidBrush(Color.FromArgb(0xff << 24 | color));
        using var outline = new Pen(ink, 10) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        using var white = new Pen(light, 6) { StartCap = LineCap.Square, EndCap = LineCap.Square };
        using var shadow = new SolidBrush(Color.FromArgb(45, Color.Black));
        // 데스크톱 TV와 같은 중심·배율에서 출발해 몸집이 작아지면 팔다리를 폅니다.
        float fold = 1 - reveal;
        if (reveal > .3f) g.FillEllipse(shadow, 37 + bounce/2, 187, 118 - bounce, 9);
        g.TranslateTransform(96 + (row == 5 ? 4 * phase : 0), 123 - bounce - 19.875f * fold);
        g.RotateTransform(running ? 8 * direction : row == 8 ? 5 * phase : row == 3 ? -4 : 0);
        float zoom = .575f + (1 / .96f - .575f) * fold;
        g.ScaleTransform(zoom, zoom);
        g.TranslateTransform(-120, -99);
        float look = direction * 14 + (row == 8 ? phase*10 : 0);
        for (int side = -1; side <= 1; side += 2)
        {
            float foot = 120 + side * 60;
            float step = running ? phase * side * direction : 0;
            float sole = 199 - Math.Max(0, step*28) - 40 * fold;
            g.DrawLine(outline, foot, 161, foot+38*step, sole);
            g.FillEllipse(ink, foot-18+38*step, sole-10, 37, 15);
            bool wave = row == 3 && side == 1;
            float handX = 120 + side * (wave ? 136 + 10 * phase : 132 - 42 * fold);
            float handY = wave ? 51 - 10*phase : 133 + (running ? 19*step : 5*phase);
            g.DrawLine(outline, 120 + side * 102, 100, handX, handY);
            g.FillEllipse(ink, handX-11, handY-11, 22, 22);
            g.FillEllipse(light, handX-7, handY-7, 14, 14);
            float tip = 120 + side * 45 + 7 * phase;
            float top = -32 + 60 * fold;
            g.DrawLine(outline, 120, 17, tip, top);
            g.FillEllipse(ink, tip-10, top-10, 20, 20);
            g.FillEllipse(light, tip-6, top-6, 12, 12);
        }
        tv.Draw(live ?? new Frame
        {
            Mode = row == 4 ? Screen.Refill : Screen.OnAir, Global = color, Five = color,
            Fraction = row == 7 ? (k+1.0)/count : row == 5 ? .08 : row == 4 ? 1 : .56 + .06 * phase
        });
        g.DrawImage(tv.Image, new Rectangle(0, 0, 240, 185), 0, 0, 240, 185, GraphicsUnit.Pixel);
        if (reveal < FaceAt) return;
        foreach (int x in new[] { 77, 163 })
        {
            float eye = x + look;
            if (row == 5)
            {
                g.DrawLine(white, eye-9, 46, eye+9, 64);
                g.DrawLine(white, eye+9, 46, eye-9, 64);
            }
            else if (row == 4 || row == 3 && x == 163)
                g.DrawLines(white,new[] { new PointF(eye-10,58),new PointF(eye,47),new PointF(eye+10,58) });
            else if (reveal < .85f || row == 0 && k == 2 || row == 6 && k == 4)
                g.FillRectangle(light,eye-11,53,22,5);
            else
            {
                g.FillRectangle(light,eye-8,42,16,26);
                g.FillRectangle(Brushes.White,eye-5,45,6,6);
            }
            g.FillRectangle(Brushes.LightSalmon,eye-9,74,18,5);
        }
        if (row == 6)
            for (int i=0;i<3;i++) g.FillEllipse(light,103+14*i,i==k%3?65:72,7,7);
        else
        {
            g.FillRectangle(light,107+look,row==5?71:78,26,5);
            g.FillRectangle(light,102+look,row==5?75:70,5,9);
            g.FillRectangle(light,133+look,row==5?75:70,5,9);
        }
        if (row == 8)
        {
            float lens = 166+look;
            g.DrawLine(outline,lens+22,80,lens+43,116);
            g.DrawEllipse(white,lens-30,26,60,60);
        }
    }
}
