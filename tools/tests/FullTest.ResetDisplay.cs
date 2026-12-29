using System;
using System.Globalization;
using System.IO;
using ResetCast.Sources;
using ResetCast.Tv;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    private static void ResetDisplayChecks()
    {
        var seoul = City.Results("{\"results\":[{\"name\":\"Seoul\",\"latitude\":37.57,\"longitude\":126.98," +
            "\"timezone\":\"Asia/Seoul\"}]}")[0];
        Require(seoul.Zone?.Id == "Korea Standard Time" && seoul.ZoneId == "Asia/Seoul", "Seoul time zone");
        var config = new IniFile { ["WeatherCity"] = seoul.Label, ["WeatherLat"] = seoul.Latitude,
            ["WeatherLon"] = seoul.Longitude, ["WeatherZone"] = seoul.ZoneId };
        Require(City.Load(config).Zone?.Id == seoul.Zone.Id, "restore weather time zone");
        config["WeatherZone"] = "";
        var legacy = City.Load(config);
        var now = new DateTimeOffset(2026, 12, 29, 10, 20, 29, TimeSpan.FromHours(9));
        var weather = Weather.Read("{\"timezone\":\"Asia/Seoul\",\"current\":{\"time\":" + now.ToUnixTimeSeconds() +
            ",\"temperature_2m\":2,\"weather_code\":3,\"is_day\":1}}", now);
        Require(legacy.Zone == null && legacy.Path.Contains("timezone=auto") && legacy.SetZone(weather.ZoneId) &&
            legacy.Zone.Id == seoul.Zone.Id && !legacy.Path.Contains("timezone=auto"), "legacy city migration");
        Require(CityTime.Resolve("Unknown/Place") == null && CityTime.Convert(now, null) == now.ToLocalTime() &&
            CityTime.Convert(now, null).Offset == now.ToLocalTime().Offset, "PC fallback");

        var ny = CityTime.Resolve("America/New_York");
        Require(ny != null && CityTime.Convert(now, ny).Offset.TotalHours == -5 &&
                CityTime.Convert(now.AddMonths(-5), ny).Offset.TotalHours == -4, "offset on event date");
        var window = new AlertWindow
        {
            Start = new DateTimeOffset(2026, 12, 29, 0, 58, 0, TimeSpan.Zero),
            End = new DateTimeOffset(2026, 12, 30, 7, 59, 0, TimeSpan.Zero)
        };
        var recorded = new DateTimeOffset(2026, 12, 19, 7, 30, 16, TimeSpan.Zero);
        var data = ResetParser.Apply(new GlobalState(), ResetFeed.Forecast,
            J.Parse(File.ReadAllText(Path.Combine(FixtureDirectory(), "cr_forecast_watch.json"))), recorded);
        Require(data.Official && data.Watch(recorded) && !data.Confirmed, "real overnight watch");
        var original = CultureInfo.CurrentUICulture;
        try
        {
            foreach (string lang in new[] { "ko-KR", "en-US" })
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(lang);
                Frame Watch(AlertWindow w, DateTimeOffset at, TimeZoneInfo zone)
                {
                    var f = new Frame { Mode = Screen.Watch };
                    TvWindow.WatchFace(ref f, w, at, zone);
                    return f;
                }
                var before = Watch(window, now.AddHours(-1), seoul.Zone);
                var during = Watch(window, now, seoul.Zone);
                var abroad = Watch(window, now, ny);
                Require(before.Head == "WATCH STARTS" && before.When == Voice.Pick("12월 29일 09:58", "DEC 29 09:58") &&
                    before.Big == Voice.Pick("38분", "38M") && before.Fraction == 0, "watch starts");
                Require(during.Head == "WATCH ENDS" && during.When == Voice.Pick("12월 30일 16:59", "DEC 30 16:59") &&
                    during.Big == Voice.Pick("30시간 39분", "30H 39M") && during.Zone == "KST" &&
                    during.Fraction is > 0 and < .02, "overnight watch deadline");
                Require(abroad.Big == during.Big && abroad.When.EndsWith("02:59") && abroad.Zone == "UTC-5",
                    "same interval in another city");
                string message = Voice.Watch(window, false, seoul.Zone);
                Require(message.Contains(before.When + " KST") && message.Contains(during.When + " KST"),
                    "both boundaries in notification");
                Require(Watch(data.Window, recorded, seoul.Zone).When == Voice.Pick("12월 20일 09:00", "DEC 20 09:00"),
                    "real watch date");
                var target = Watch(new AlertWindow { Target = now.AddMinutes(1) }, now, seoul.Zone);
                var unknown = Watch(null, now, seoul.Zone);
                Require(target.Head == "WATCH TARGET" && unknown.When == null && unknown.Big == "--:--" &&
                    Watch(window, window.End.Value, ny).When == null, "no invented deadline");
                foreach (var f in new[] { before, during, abroad, target, unknown })
                {
                    foreach (char c in Renderer.Header(f.Head) + f.Big + f.When + f.Foot)
                        Require(c <= 127 || ScreenGlyphs.Characters.IndexOf(c) >= 0, "reset glyph " + c);
                    foreach (float scale in new[] { .75f, 1, 1.125f, 1.5f, 2.25f })
                    {
                        using var tv = new Renderer(scale);
                        tv.Draw(f);
                        if (f.When == null) continue;
                        int lines = 0;
                        for (int y = (int)(96*scale); y < 117*scale; y++)
                            for (int x = (int)(32*scale); x < 208*scale; x++)
                                if (tv.Image.GetPixel(x, y).B > 145) { lines++; break; }
                        Require(lines >= 9*scale, "date taller than the seven-pixel footer");
                    }
                }
            }
        }
        finally { CultureInfo.CurrentUICulture = original; }
    }
}
