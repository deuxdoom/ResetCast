using System;
using System.Diagnostics;
using System.Windows.Forms;
using ResetCast.Sources;
using static ResetCast.Voice;

namespace ResetCast.Tv;

internal sealed partial class TvWindow
{
    private string clockMode;
    private City city;
    private Weather weather;
    private Http weatherClient;
    private long weatherDue;
    private bool waiting, choosing;

    private void ClockMenu()
    {
        clockMode = settings?.Config["ClockMode"]?.ToLowerInvariant() switch
        {
            "fixed" => "fixed", "off" => "off", _ => "rotate"
        };
        city = City.Load(settings?.Config);
        brain.DisplayZone = city?.Zone;
        var clock = menu.Items.Entry(Pick("탁상시계", "Desk clock"), glyph: MenuGlyph.Clock).DropDownItems;
        void Mode(string value, string label)
        {
            var entry = clock.Entry(label, (_, __) =>
            {
                clockMode = value;
                if (settings != null)
                {
                    settings.Config["ClockMode"] = value;
                    Save(settings.Config);
                }
                if (value == "off") StopWeather();
                page = 0;
                cycle.Reset();
                Render(true);
            });
            menu.Opening += delegate { entry.Checked = value == clockMode; };
        }
        Mode("fixed", Pick("시계 고정", "Keep clock on"));
        Mode("rotate", Pick("채널에 포함", "Include in rotation"));
        Mode("off", Pick("끄기", "Off"));
        clock.Add("-");
        var location = clock.Entry("", (_, __) => ChooseCity());
        var off = clock.Entry(Pick("날씨 끄기", "Turn off weather"), (_, __) => SetCity(null));
        clock.Entry(Pick("날씨 출처 · Open-Meteo", "Weather by Open-Meteo"), (_, __) => WeatherLink());
        menu.Opening += delegate
        {
            location.Text = Pick("날씨 지역 선택…", "Choose city…") +
                (city == null ? "" : "   " + city.Label.Replace("&", "&&"));
            off.Enabled = city != null;
        };
    }

    private static void WeatherLink()
    {
        try { Process.Start("https://open-meteo.com/")?.Dispose(); }
        catch (System.ComponentModel.Win32Exception) { }
    }

    private void ChooseCity()
    {
        if (choosing) return;
        choosing = true;
        try
        {
            using var picker = new CityPicker();
            if (picker.ShowDialog(this) == DialogResult.OK && picker.Choice != null) SetCity(picker.Choice);
        }
        finally
        {
            choosing = false;
            Render(false);
        }
    }

    private void SetCity(City value)
    {
        StopWeather();
        city = value;
        brain.DisplayZone = city?.Zone;
        if (city != null)
        {
            if (clockMode == "off") clockMode = "rotate";
            page = IdleCycle.Clock;
            automatic = uptime.ElapsedMilliseconds + IdleCycle.ClockPreviewMs;
        }
        if (settings != null)
        {
            var ini = settings.Config;
            ini["WeatherCity"] = city?.Label ?? "";
            ini["WeatherLat"] = city?.Latitude ?? "";
            ini["WeatherLon"] = city?.Longitude ?? "";
            ini["WeatherZone"] = city?.ZoneId ?? "";
            ini["ClockMode"] = clockMode;
            Save(ini);
        }
        Render(true);
    }

    private void StopWeather()
    {
        weatherClient?.Dispose();
        weatherClient = null;
        waiting = false;
        weatherDue = 0;
        weather = null;
    }

    // 구버전의 도시 설정은 첫 날씨 응답에서 시간대도 함께 복원합니다.
    private void UpdateClock(DateTimeOffset now, long ms, ref double delay)
    {
        if (city == null || clockMode == "off") return;
        if (weather != null && !weather.Fresh(now)) { weather = null; weatherDue = 0; }
        if (waiting) return;
        if (ms < weatherDue)
        {
            delay = Math.Min(delay, weatherDue - ms);
            return;
        }
        waiting = true;
        var client = weatherClient ??= new Http("https://api.open-meteo.com");
        string path = city.Path;
        System.Threading.ThreadPool.QueueUserWorkItem(_ =>
        {
            var report = Weather.Read(client.Get(path), DateTimeOffset.UtcNow);
            Dispatch(() =>
            {
                if (client != weatherClient) return;
                if (city.Zone == null && city.SetZone(report?.ZoneId))
                {
                    brain.DisplayZone = city.Zone;
                    if (settings != null)
                    {
                        settings.Config["WeatherZone"] = city.ZoneId;
                        Save(settings.Config);
                    }
                }
                weather = report;
                waiting = false;
                weatherDue = uptime.ElapsedMilliseconds + (report == null ? 5 : 15) * 60000L;
            });
        });
    }
}
