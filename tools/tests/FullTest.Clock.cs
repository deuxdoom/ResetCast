using System;
using System.Globalization;
using ResetCast.Sources;
using ResetCast.Tv;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    private static void ClockChecks()
    {
        var t = new DateTimeOffset(2026, 12, 14, 23, 59, 0, TimeSpan.FromHours(9));
        string Sample(int code, int day = 1) => "{\"current\":{\"time\":" + t.ToUnixTimeSeconds() +
            ",\"temperature_2m\":-3.5,\"weather_code\":" + code + ",\"is_day\":" + day + "}}";
        var night = Weather.Read(Sample(0, 0), t);
        Require(night?.Icon == Sky.Moon && night.Temperature == -4, "night temperature");
        Require(Weather.Read(Sample(0), t)?.Icon == Sky.Sun &&
                Weather.Read(Sample(2), t)?.Icon == Sky.Partly &&
                Weather.Read(Sample(2, 0), t)?.Icon == Sky.PartlyNight &&
                Weather.Read(Sample(45), t)?.Icon == Sky.Fog &&
                Weather.Read(Sample(65), t)?.Icon == Sky.Rain &&
                Weather.Read(Sample(85), t)?.Icon == Sky.Snow &&
                Weather.Read(Sample(96), t)?.Icon == Sky.Storm, "weather types");
        Require(Weather.Read(Sample(5), t) == null && Weather.Read(Sample(2), t.AddHours(1)) == null &&
                Weather.Read(Sample(0), t.AddMinutes(-8)) == null && Weather.Read(null, t) == null &&
                Weather.Read("{", t) == null && Weather.Read(Sample(2).Replace("-3.5", "null"), t) == null,
                "unknown, expired and invalid weather");
        var city = City.Results("{\"results\":[{\"name\":\"서울특별시\",\"country_code\":\"KR\"," +
            "\"latitude\":37.566,\"longitude\":126.9784},{\"name\":\"Invalid\",\"latitude\":93,\"longitude\":3}]}");
        Require(CityPicker.SearchName("서울") == "서울특별시" && city.Count == 1 &&
                city[0].Path.Contains("latitude=37.57&longitude=126.98") && !city[0].Path.Contains("서울"),
                "Seoul search and city coordinates");
        var config = new IniFile { ["WeatherCity"] = city[0].Label, ["WeatherLat"] = city[0].Latitude,
                                   ["WeatherLon"] = city[0].Longitude };
        Require(City.Load(config)?.Path == city[0].Path, "saved city");
        config["WeatherLat"] = "37&other=42";
        Require(City.Load(config) == null && City.Load(null) == null && City.Results(null).Count == 0, "opt in");
        var cycle = new IdleCycle(null);
        double delay = double.MaxValue;
        foreach (int ms in new[] { 0, 1599, 1600, 1999, 2000, 3600, 59999, 60000 })
        {
            var local = t.AddMilliseconds(ms);
            delay = double.MaxValue;
            bool hidden = TvWindow.ClockBlink(local, ref delay);
            int phase = ms % 2000;
            Require(hidden == (phase >= 1600) && delay == (hidden ? 2000 : 1600) - phase, "two-second clock pulse");
            var face = TvWindow.ClockFace(new Frame { Blink = hidden }, local, night, true, false);
            Require(face.Big.Length == 5 && face.Big[2] == (hidden ? ' ' : ':'), "fixed clock spacing");
        }
        delay = 25;
        TvWindow.ClockBlink(t, ref delay);
        Require(delay == 25, "clock does not delay an incoming alert");
        int mask = IdleCycle.Mask(true, true, true, false, true);
        foreach (int channel in new[] { 1, 2, 3, 5, 1 })
        {
            long now = cycle.Channel == 0 ? 0 : cycle.Since + 15000;
            delay = double.MaxValue;
            Require(cycle.Select(now, mask, 1, false, ref delay) == channel, "clock channel order");
            if (channel == IdleCycle.Clock) Require(delay == 15000 && cycle.Act == 0, "quiet clock");
        }
        var prior = CultureInfo.CurrentUICulture;
        try
        {
            foreach (string lang in new[] { "ko-KR", "en-US" })
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(lang);
                CityDialog(city[0]);
                Frame a = TvWindow.ClockFace(default, t, night, true, false);
                Frame b = TvWindow.ClockFace(default, t.AddMinutes(1), null, false, false);
                Require(a.Big == "23:59" && b.Big == "00:00" && a.Foot.Contains("-4°C") &&
                        a.Head.Contains(Voice.Ko ? "월요일" : "MON") && b.Head.Contains(Voice.Ko ? "화요일" : "TUE"),
                        "local midnight");
                foreach (float scale in new[] { .75f, 1f, 1.5f, 2.25f })
                {
                    using var tv = new Renderer(scale);
                    tv.Draw(b);
                    tv.Draw(a, from: b, turn: .5);
                    foreach (Sky icon in Enum.GetValues(typeof(Sky)))
                    {
                        a.Sky = icon;
                        a.Foot = "-15°C  " + TvWindow.Condition(icon);
                        foreach (char c in a.Head + a.Foot)
                            if (c > 127 && c != '°') Require(ScreenGlyphs.Characters.Contains(c.ToString()), "clock glyph");
                        tv.Draw(a);
                    }
                }
            }
        }
        finally { CultureInfo.CurrentUICulture = prior; }
    }
}
