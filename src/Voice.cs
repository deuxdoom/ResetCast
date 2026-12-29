using System;
using System.Globalization;
using ResetCast.Sources;

namespace ResetCast;

internal static class Voice
{
    internal static bool Ko => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ko";
    internal static string Pick(string ko, string en) => Ko ? ko : en;

    private static string Time(DateTimeOffset at) => at.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);

    internal static string Forecast(GlobalState data, DateTimeOffset now)
    {
        int? p = data.Probability24;
        string text = Pick($"앞으로 24시간 내 리셋 확률은 {p}%입니다.", $"{p}% chance of a reset in the next 24 hours.");
        if (!(data.StartHour is int start && data.EndHour is int end) || start == end) return text;
        var day = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var a = day.AddHours(start);
        var b = day.AddHours(end > start ? end : end + 24);
        if (now >= b) { a = a.AddDays(1); b = b.AddDays(1); }
        string range = Time(a) + "–" + Time(b);
        return text + Pick($" 유력 시간대는 {range}입니다.", $" Likely {range}.");
    }

    internal static string Landed(bool away) => away
        ? Pick("자리를 비운 동안 리셋되었습니다.", "A global reset landed while you were away.")
        : Pick("글로벌 리셋이 확정되었습니다.", "Global reset landed.");

    internal static string Watch(AlertWindow w, bool update, TimeZoneInfo zone = null)
    {
        var text = update ? Pick("리셋 예고가 바뀌었습니다.", "Watch updated.") :
                            Pick("리셋 예고가 떴습니다.", "Reset watch is on.");
        string Stamp(DateTimeOffset at)
        {
            var local = CityTime.Convert(at, zone);
            return CityTime.Date(local) + " " + CityTime.Label(local, zone);
        }
        if (w?.Start is DateTimeOffset start) text += Pick("\n시작 ", "\nStarts ") + Stamp(start);
        if (w?.End is DateTimeOffset end) text += Pick("\n마감 ", "\nEnds ") + Stamp(end);
        else if (w?.Target is DateTimeOffset at) text += Pick("\n예정 ", "\nExpected ") + Stamp(at);
        return text;
    }

    internal static string Soon(DateTimeOffset start, DateTimeOffset now)
    {
        int m = (int)Math.Ceiling((start - now).TotalMinutes);
        return Pick($"{m}분 뒤 예고 시간대가 시작됩니다.", $"Reset window starts in {m} min.");
    }

    internal static string Limit(bool week) => week ? Pick("주간", "weekly") : Pick("5시간", "5h");

    internal static string Before(bool week, TimeSpan left, int percent)
    {
        int m = (int)Math.Ceiling(left.TotalMinutes);
        string time = m % 60 == 0 ? Pick($"{m / 60}시간", $"{m / 60}h") : Pick($"{m}분", $"{m} min");
        if (percent > 0)
            return Pick($"주간 한도가 {percent}% 남았고 {time} 뒤 리셋됩니다. 지금 쓰는 것이 좋습니다.",
                        $"{percent}% of your weekly limit left, resets in {time}. Use it.");
        return Pick($"{Limit(week)} 한도가 {time} 뒤 충전될 예정입니다.",
                    $"Your {Limit(week)} limit is due to refill in {time}.");
    }

    internal static string Refill(bool week) => Pick($"{Limit(week)} 한도가 충전되었습니다.",
                                                       $"Your {Limit(week)} limit is back.");

    internal static string Expire(DateTimeOffset expire, DateTimeOffset now)
    {
        int day = (expire.ToLocalTime().Date - now.ToLocalTime().Date).Days;
        string when = day == 1 ? Pick("내일", "tomorrow") : Pick("오늘", "today");
        return Pick($"적립 리셋 1개가 {when} {Time(expire)}에 만료됩니다.",
                    $"A banked reset expires {when} at {Time(expire)}.");
    }

    internal static string Grant(int n) => Pick($"적립 리셋 {n}개가 지급되었습니다.",
                                               n == 1 ? "You got a banked reset." : $"You got {n} banked resets.");
}
