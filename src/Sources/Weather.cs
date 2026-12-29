using System;
using System.Collections.Generic;
using System.Globalization;

namespace ResetCast.Sources;

internal sealed class City
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;
    internal readonly string Label, Latitude, Longitude;
    internal string ZoneId { get; private set; }
    internal TimeZoneInfo Zone { get; private set; }

    internal bool SetZone(string id)
    {
        var zone = CityTime.Resolve(id);
        if (zone == null) return false;
        Zone = zone;
        ZoneId = id;
        return true;
    }

    private City(string label, double lat, double lon)
    {
        Label = label;
        // 도시 중심 좌표만 소수점 두 자리로 저장합니다.
        Latitude = lat.ToString("0.00", Invariant);
        Longitude = lon.ToString("0.00", Invariant);
    }

    public override string ToString() => Label;
    internal string Path => "/v1/forecast?latitude=" + Latitude + "&longitude=" + Longitude +
        "&current=temperature_2m,weather_code,is_day&timeformat=unixtime" + (Zone == null ? "&timezone=auto" : "");

    private static City Create(string label, double lat, double lon, string zone)
    {
        if (string.IsNullOrWhiteSpace(label) || label.Length > 128 ||
            !(Math.Abs(lat) <= 90 && Math.Abs(lon) <= 180)) return null;
        foreach (char c in label) if (char.IsControl(c)) return null;
        var city = new City(label, lat, lon);
        city.SetZone(zone);
        return city;
    }

    internal static City Load(IniFile ini)
    {
        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        return double.TryParse(ini?["WeatherLat"], style, Invariant, out double lat) &&
               double.TryParse(ini?["WeatherLon"], style, Invariant, out double lon)
               ? Create(ini["WeatherCity"], lat, lon, ini["WeatherZone"]) : null;
    }

    internal static List<City> Results(string json)
    {
        var result = new List<City>();
        if (json == null) return result;
        try
        {
            if (!(J.Get(J.Parse(json), "results") is List<object> rows)) return result;
            foreach (var row in rows)
            {
                if (!(J.Get(row, "name") is string name) || !(J.Get(row, "latitude") is double lat) ||
                    !(J.Get(row, "longitude") is double lon)) continue;
                if (J.Get(row, "admin1") is string area && area != name) name += ", " + area;
                if (J.Get(row, "country_code") is string code) name += " (" + code + ")";
                var city = Create(name, lat, lon, J.Get(row, "timezone") as string);
                if (city != null) result.Add(city);
                if (result.Count >= 8) break;
            }
        }
        catch (FormatException) { }
        return result;
    }
}

internal enum Sky { Sun, Moon, Partly, PartlyNight, Cloud, Fog, Rain, Snow, Storm }

internal sealed class Weather
{
    internal readonly DateTimeOffset At;
    internal readonly Sky Icon;
    internal readonly int Temperature;
    internal readonly string ZoneId;

    private Weather(DateTimeOffset at, Sky icon, int temperature, string zone)
    {
        At = at;
        Icon = icon;
        Temperature = temperature;
        ZoneId = zone;
    }

    internal bool Fresh(DateTimeOffset now) => At <= now.AddMinutes(5) && At > now.AddHours(-1);

    internal static Weather Read(string json, DateTimeOffset now)
    {
        if (json == null) return null;
        try
        {
            var data = J.Parse(json);
            var current = J.Get(data, "current");
            if (!(J.Get(current, "time") is double ts) || ts < 0 || ts > 253402300799 || ts % 1 != 0 ||
                !(J.Get(current, "temperature_2m") is double temp) || temp < -100 || temp > 70 ||
                !(J.Get(current, "weather_code") is double code) || code % 1 != 0 ||
                !(J.Get(current, "is_day") is double day) || day is not (0 or 1)) return null;
            Sky? sky = code switch
            {
                0 or 1 => day == 1 ? Sky.Sun : Sky.Moon,
                2 => day == 1 ? Sky.Partly : Sky.PartlyNight,
                3 => Sky.Cloud,
                45 or 48 => Sky.Fog,
                51 or 53 or 55 or 56 or 57 or 61 or 63 or 65 or 66 or 67 or 80 or 81 or 82 => Sky.Rain,
                71 or 73 or 75 or 77 or 85 or 86 => Sky.Snow,
                95 or 96 or 99 => Sky.Storm,
                _ => null
            };
            if (!sky.HasValue) return null;
            var report = new Weather(DateTimeOffset.FromUnixTimeSeconds((long)ts), sky.Value,
                                     (int)Math.Round(temp, MidpointRounding.AwayFromZero), J.Get(data, "timezone") as string);
            return report.Fresh(now) ? report : null;
        }
        catch (FormatException) { return null; }
    }
}
