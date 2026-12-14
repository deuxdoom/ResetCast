using System;

namespace ResetCast.Tv;

internal sealed partial class Renderer
{
    // 숫자 영역만 잠시 얼굴로 사용합니다. 진행 바, LED와 바닥글은 계속 실측값을 표시합니다.
    private void Expression(int act, int age)
    {
        double t = age / (double)IdleCycle.ActMs;
        double phase = 2 * Math.PI * t;
        double envelope = Math.Sin(Math.PI * t);
        int sway = (int)Math.Round(8 * Math.Sin(phase * 2) * envelope);
        int look = act switch
        {
            1 => (int)Math.Round(-12 * Math.Cos(phase) * envelope),
            3 => sway, 4 => (int)Math.Round(10 * Math.Sin(phase)), _ => 0
        };
        int y = 60 + (act == 2 ? (int)(8*envelope) : act == 3 ? sway/2 : 0);
        bool closed = age < 110 || age > 2400 || act == 2 && age is > 200 and < 2200;
        void Block(int x, int top, int w, int h, int color = Cyan) =>
            g.FillRectangle(Brush(color), x, top, w, h);

        for (int side = -1; side <= 1; side += 2)
        {
            int x = 120 + side*36 + look;
            if (closed)
            {
                Block(x-10, y, 20, 4);
                if (act == 2) Block(x-6, y+4, 12, 2);
            }
            else if (act == 3)
            {
                Block(x-10, y, 4, 5);
                Block(x-6, y-4, 4, 5);
                Block(x-2, y-8, 5, 5);
                Block(x+3, y-4, 4, 5);
                Block(x+7, y, 4, 5);
            }
            else
            {
                Block(x-7, y-10, 14, 20);
                Block(x-4, y-8, 5, 5, White);
            }
            Block(x - 7 + side * 4, y + 14, 14, 4, 0xffa28a);
        }
        int mouth = 120 + look;
        if (act is 2 or 3)
        {
            int h = 4 + (int)(6 * Math.Abs(Math.Sin(phase * 3)));
            Block(mouth-5, y+10, 10, h);
            if (h > 6) Block(mouth-2, y+13, 4, h-5, 0x122232);
        }
        else
        {
            Block(mouth-12, y+10, 4, 7);
            Block(mouth+8, y+10, 4, 7);
            Block(mouth-8, y+17, 16, 4);
        }

        if (closed && act != 2) return;
        if (act == 1)
        {
            int x = 120 - (int)(67 * Math.Cos(phase));
            int top = 34 + (int)(8 * Math.Abs(Math.Cos(3 * phase)));
            Block(x-6, top, 14, 3, Amber);
            Block(x, top-5, 3, 13, Amber);
            Block(x-1, top-1, 5, 5, White);
        }
        else if (act == 2)
        {
            for (int k = 0; k < 2; k++)
            {
                double p = (t*2 + k*.5) % 1;
                int x = 154+(int)(27*p), top = 50-(int)(21*p);
                int n = p < .5 ? 2 : 3;
                Block(x, top, 5*n, n);
                for (int i = 1; i <= 3; i++) Block(x+(4-i)*n, top+i*n, n, n);
                Block(x, top+4*n, 5*n, n);
            }
        }
        else if (act == 3)
        {
            for (int k = -1; k <= 1; k += 2)
            {
                int x = 120 + k*66, top = 40 + k*sway;
                Block(x, top, 3, 16, Mint);
                Block(x, top, 8, 4, Mint);
                Block(x-6, top+12, 9, 6, Mint);
            }
        }
        else
        {
            int x = 156 + look;
            g.FillEllipse(Brush(White, 52), x-16, y-16, 32, 32);
            for (int i = 0; i < 5; i++) Block(x+11+i*3, y+11+i*3, 6, 6, 0x649cd6);
            Block(x-9, y-17, 18, 3, White);
            Block(x-9, y+14, 18, 3, White);
            for (int side = -1; side <= 1; side += 2)
            {
                Block(x-1+side*15, y-9, 3, 18, White);
                for (int i=0; i<3; i++)
                {
                    Block(x-2+side*(10+2*i), y-15+2*i, 4, 4, White);
                    Block(x-2+side*(10+2*i), y+11-2*i, 4, 4, White);
                }
            }
        }
    }
}
