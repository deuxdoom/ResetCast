using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using ResetCast.Tv;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    // Codex 8×9 프레임 시트. 정해진 프레임 밖의 셀은 투명하게 남깁니다.
    private static void Pet(string path)
    {
        int[] counts = { 6, 8, 8, 4, 5, 8, 6, 6, 6 };
        using var sheet = new Bitmap(1536, 1872, PixelFormat.Format32bppPArgb);
        using var tv = new Renderer(1);
        using (var g = Graphics.FromImage(sheet))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            for (int row = 0; row < 9; row++)
                for (int col = 0; col < counts[row]; col++)
                {
                    int left = col * 192, top = row * 208;
                    var state = g.Save();
                    g.SetClip(new Rectangle(left, top, 192, 208));
                    g.TranslateTransform(left, top);
                    PetPose(g, tv, row, col, counts[row]);
                    g.Restore(state);
                }
        }
        for (int row = 0; row < 9; row++)
            for (int col = 0; col < 8; col++)
            {
                int x = col * 192, y = row * 208;
                bool used = col < counts[row];
                Require(sheet.GetPixel(x+96, y+115).A == (used ? 255 : 0), "pet cell");
                for (int i = 0; i < 208; i++)
                    Require(sheet.GetPixel(x, y+i).A == 0 && sheet.GetPixel(x+191, y+i).A == 0, "pet edge");
                for (int i = 0; i < 192; i++)
                    Require(sheet.GetPixel(x+i, y).A == 0 && sheet.GetPixel(x+i, y+207).A == 0, "pet edge");
            }
        sheet.Save(path, ImageFormat.Png);
        Require(new FileInfo(path).Length <= 20 * 1024 * 1024, "pet size");
    }

    private static void PetPose(Graphics g, Renderer tv, int row, int k, int count)
    {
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
        using var shadow = new SolidBrush(Color.FromArgb(45, 12, 24, 40));
        g.FillEllipse(shadow, 37 + bounce/2, 187, 118 - bounce, 9);
        g.TranslateTransform(96 + (row == 5 ? 4 * phase : 0), 123 - bounce);
        g.RotateTransform(running ? 8 * direction : row == 8 ? 5 * phase : row == 3 ? -4 : 0);
        g.ScaleTransform(.575f, .575f);
        g.TranslateTransform(-120, -99);
        float look = direction * 14 + (row == 8 ? phase*10 : 0);
        for (int side = -1; side <= 1; side += 2)
        {
            float foot = 120 + side * 60;
            float step = running ? phase * side * direction : 0;
            g.DrawLine(outline, foot, 161, foot+38*step, 199 - Math.Max(0, step*28));
            g.FillEllipse(ink, foot-18+38*step, 189-Math.Max(0, step*28), 37, 15);
            bool wave = row == 3 && side == 1;
            float handX = 120 + side * (wave ? 136 + 10 * phase : 132);
            float handY = wave ? 51 - 10*phase : 133 + (running ? 19*step : 5*phase);
            g.DrawLine(outline, 120 + side * 102, 100, handX, handY);
            g.FillEllipse(ink, handX-11, handY-11, 22, 22);
            g.FillEllipse(light, handX-7, handY-7, 14, 14);
            float tip = 120 + side * 45 + 7 * phase;
            g.DrawLine(outline, 120, 17, tip, -32);
            g.FillEllipse(ink, tip-10, -42, 20, 20);
            g.FillEllipse(light, tip-6, -38, 12, 12);
        }
        tv.Draw(new Frame
        {
            Mode = row == 4 ? Screen.Refill : Screen.OnAir, Global = color, Five = color,
            Fraction = row == 7 ? (k+1.0)/count : row == 5 ? .08 : row == 4 ? 1 : .56 + .06 * phase
        });
        g.DrawImage(tv.Image, new Rectangle(0, 0, 240, 185), 0, 0, 240, 185, GraphicsUnit.Pixel);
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
            else if (row == 0 && k == 2 || row == 6 && k == 4)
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
