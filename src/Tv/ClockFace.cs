using System;
using System.Globalization;
using ResetCast.Sources;
using static ResetCast.Voice;

namespace ResetCast.Tv;

internal sealed partial class TvWindow
{
    private static readonly string[] Days = { "일", "월", "화", "수", "목", "금", "토" };

    internal static string Condition(Sky icon) => icon switch
    {
        Sky.Sun or Sky.Moon => Pick("맑음", "CLEAR"),
        Sky.Partly or Sky.PartlyNight => Pick("구름조금", "PARTLY"),
        Sky.Cloud => Pick("흐림", "CLOUDY"),
        Sky.Fog => Pick("안개", "FOG"),
        Sky.Rain => Pick("비", "RAIN"),
        Sky.Snow => Pick("눈", "SNOW"),
        _ => Pick("뇌우", "STORM")
    };

    // 시계가 표시되는 동안에만 기존 타이머를 콜론이 바뀌는 시각에 맞춥니다.
    internal static bool ClockBlink(DateTimeOffset local, ref double delay)
    {
        int phase = local.Second % 2 * 1000 + local.Millisecond;
        bool hidden = phase >= 1600;
        delay = Math.Min(delay, (hidden ? 2000 : 1600) - phase);
        return hidden;
    }

    internal static Frame ClockFace(Frame frame, DateTimeOffset local, Weather weather, bool city, bool waiting)
    {
        frame.Mode = Screen.Clock;
        frame.Badge = null;
        frame.Head = Ko ? local.ToString("MM월 dd일 ", CultureInfo.InvariantCulture) + Days[(int)local.DayOfWeek] + "요일"
                        : local.ToString("MMM dd  ddd", CultureInfo.InvariantCulture).ToUpperInvariant();
        frame.Big = local.ToString(frame.Blink ? "HH mm" : "HH:mm", CultureInfo.InvariantCulture);
        frame.Sky = weather?.Icon;
        frame.Foot = weather != null ? weather.Temperature.ToString(CultureInfo.InvariantCulture) + "°C  " + Condition(weather.Icon) :
            !city ? Pick("날씨 지역 선택", "SET WEATHER CITY") :
            waiting ? Pick("날씨 확인 중", "WEATHER...") : Pick("날씨 정보 없음", "NO WEATHER");
        return frame;
    }
}

internal sealed partial class Renderer
{
    private void Clock(Frame f)
    {
        Text(f.Head, 34, 2, Cyan);
        Text(f.Big, 55, 5.5f, White);
        if (f.Sky == null)
        {
            Text(f.Foot, 108, Ko ? 1.75f : 1.5f, Cyan);
            return;
        }
        float offset = 17;
        g.TranslateTransform(offset, 0);
        Text(f.Foot, 103, f.Foot.Length >= (Ko ? 11 : 13) ? 1.55f : 1.75f, Mint);
        g.TranslateTransform(-offset, 0);
        WeatherIcon(g, fill, f.Sky.Value, 40, 98, 2);
        Text("OPEN-METEO", 121, 1, Cyan, false);
    }

    internal static void WeatherIcon(System.Drawing.Graphics canvas, System.Drawing.SolidBrush ink,
        Sky sky, int left, int top, int cell, int cloud = White)
    {
        // 13×11 픽셀. 온도와 하늘 상태는 같은 관측값에서 그립니다.
        void Pixel(int x, int y, int w, int h, int color)
        {
            ink.Color = Tint(color);
            canvas.FillRectangle(ink, left + x*cell, top + y*cell, w*cell, h*cell);
        }
        void Sun(int x, int y)
        {
            Pixel(x-2,y-1,5,3,Amber);
            Pixel(x-1,y-2,3,5,Amber);
            for (int s = -1; s <= 1; s += 2)
            {
                Pixel(x+s*4,y,1,1,Amber);
                Pixel(x,y+s*4,1,1,Amber);
                Pixel(x+s*3,y+3,1,1,Amber);
                Pixel(x+s*3,y-3,1,1,Amber);
            }
        }
        if (sky == Sky.Sun) { Sun(6,5); return; }
        if (sky is Sky.Moon or Sky.PartlyNight)
        {
            Pixel(3,3,2,5,White); Pixel(4,2,2,2,White); Pixel(4,7,6,2,White);
            Pixel(5,6,2,1,White); Pixel(9,6,2,2,White); Pixel(8,3,3,1,Amber); Pixel(9,2,1,3,Amber);
            if (sky == Sky.Moon) return;
        }
        if (sky == Sky.Partly) Sun(8,4);
        int y = sky is Sky.Partly or Sky.PartlyNight ? 4 : sky == Sky.Cloud ? 3 : 1;
        Pixel(4,y,4,2,cloud); Pixel(3,y+1,6,3,cloud);
        Pixel(1,y+2,10,3,cloud); Pixel(0,y+3,12,2,cloud); Pixel(1,y+5,10,1,0x9dc8f0);
        if (sky == Sky.Fog) { Pixel(1,8,8,1,Cyan); Pixel(4,10,8,1,Cyan); }
        if (sky == Sky.Storm)
        {
            Pixel(6,6,2,2,Amber); Pixel(4,8,4,1,Amber); Pixel(4,9,2,2,Amber);
        }
        if (sky is Sky.Rain or Sky.Snow)
            for (int i = 2; i <= 10; i += 4)
            {
                Pixel(i,8,1,2,Cyan);
                Pixel(i-1,10,1,1,Cyan);
                if (sky == Sky.Snow) Pixel(i-1,9,3,1,White);
            }
    }
}
