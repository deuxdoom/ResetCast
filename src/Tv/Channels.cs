using System;
using ResetCast.Sources;
using static ResetCast.Tv.Renderer;
using static ResetCast.Voice;

namespace ResetCast.Tv;

internal sealed partial class TvWindow
{
    private static bool Public(Screen mode) => mode is Screen.Forecast or Screen.Watch or Screen.Landed;
    internal static void ShowDate(ref Frame frame, DateTimeOffset? at, TimeZoneInfo zone)
    {
        if (!at.HasValue) return;
        var local = CityTime.Convert(at.Value, zone);
        frame.When = CityTime.Date(local);
        frame.Zone = CityTime.Label(local, zone);
    }

    internal static void WatchFace(ref Frame frame, AlertWindow window, DateTimeOffset now, TimeZoneInfo zone)
    {
        var end = window?.End ?? window?.Target;
        bool early = window?.Start > now;
        var to = early ? window.Start : end;
        if (!(to > now))
        {
            frame.Head = "! RESET WATCH";
            frame.Big = "--:--";
            frame.Foot = Pick("확정 대기 중", "AWAITING CONFIRMATION");
            return;
        }
        frame.Head = early ? "WATCH STARTS" : window.End != null || window.TargetKind == "deadline"
            ? "WATCH ENDS" : "WATCH TARGET";
        long minutes = (long)Math.Ceiling((to.Value - now).TotalMinutes);
        frame.Big = (minutes >= 60 ? minutes / 60 + Pick("시간 ", "H ") : "") + minutes % 60 + Pick("분", "M");
        if (window.Start < end)
            frame.Fraction = Math.Max(0, (now - window.Start.Value).TotalSeconds / (end.Value - window.Start.Value).TotalSeconds);
        ShowDate(ref frame, to, zone);
        frame.Foot = Notify.Source;
    }

    private static string Remaining(TimeSpan span)
    {
        int m = (int)Math.Max(0, Math.Ceiling(span.TotalMinutes));
        if (m < 1440) return $"{m / 60:00}:{m % 60:00}";
        return m / 1440 + Pick("일 ", "D ") + m % 1440 / 60 + Pick("시간", "H");
    }

    private int Led(Window w, Window prior, bool unknown)
    {
        if (unknown || status == PersonalStatus.Loading && prior != null) return Amber;
        if (w == null) return 0;
        if (prior?.UsedPercent > w.UsedPercent) return Mint;
        return w.UsedPercent >= 80 ? Amber : Cyan;
    }

    private string Outcome()
    {
        if (status == PersonalStatus.Loading) return Pick("개인 한도 확인 중", "CHECKING YOUR LIMITS");
        if (status != PersonalStatus.Ready) return Pick("개인 한도 미확인", "PERSONAL UNVERIFIED");
        bool five = current.FiveHour?.UsedPercent < before?.FiveHour?.UsedPercent;
        bool week = current.Weekly?.UsedPercent < before?.Weekly?.UsedPercent;
        if (five || week) return (five && week ? Pick("5시간 + 주간", "5H + WEEKLY") :
            five ? Pick("5시간", "5H") : Pick("주간", "WEEKLY")) + Pick(" 사용량 감소", " USAGE DOWN");
        if (before == null || current.FiveHour == null && current.Weekly == null ||
            current.FiveHour?.UsedPercent != before.FiveHour?.UsedPercent ||
            current.Weekly?.UsedPercent != before.Weekly?.UsedPercent) return Pick("글로벌 리셋 확정", "GLOBAL RESET CONFIRMED");
        return Pick("내 사용량 변화 없음", "YOUR USAGE UNCHANGED");
    }

    private Frame Compose(DateTimeOffset now, long elapsed, int page, ref double delay)
    {
        var data = brain.GlobalData;
        var mode = page switch { 1 or 3 or 4 => Screen.OnAir, 2 => Screen.Forecast, _ => brain.Mode };
        if (mode == Screen.NoSignal && current != null) mode = Screen.OnAir;
        if (mode == Screen.NoSignal && data.Probability24 != null) mode = Screen.Forecast;
        var f = new Frame
        {
            Mode = mode, Hover = hover, Blink = elapsed % 1000 >= 500,
            Global = mode == Screen.Landed ? Mint : data.Watch(now) ? Amber :
                data.PushUntil > now || data.ForecastUntil > now ? Cyan : 0,
            Five = Led(current?.FiveHour, before?.FiveHour, brain.ShortUnknown),
            Week = Led(current?.Weekly, before?.Weekly, brain.WeekUnknown),
            Badge = data.ServiceBadge(now) ? "SVC" : null
        };
        if (page == IdleCycle.Clock)
        {
            var local = DateTimeOffset.Now;
            UpdateClock(local, elapsed, ref delay);
            f.Blink = ClockBlink(local, ref delay);
            return ClockFace(f, local, weather, city != null, waiting);
        }
        if (page == 3)
        {
            var w = current?.FiveHour ?? current?.Weekly;
            f.Head = current?.FiveHour == null ? "WEEKLY LEFT" : "5H LEFT";
            f.Big = w == null ? "--" : (100 - w.UsedPercent) + "%";
            f.Fraction = w == null ? 0 : 1 - w.UsedPercent / 100.0;
            f.Foot = w == null ? status == PersonalStatus.NeedCli ? Pick("CODEX CLI 필요", "CODEX CLI REQUIRED") :
                Pick("한도 정보 없음", "NO LIMIT DATA") :
                (current.FiveHour != null && current.Weekly != null ? Pick("주간 ", "WEEK ") +
                    (100-current.Weekly.UsedPercent) + Pick("%  ", "% LEFT  ") : "") +
                (current.AvailableCount is int n ? Pick("적립 ", "CREDITS ") + n :
                    w.ResetsAt > now ? Pick("다음 리셋", "NEXT RESET") : Pick("남은 한도", "LIMIT REMAINING"));
            if (w?.ResetsAt > now && current.AvailableCount == null)
                ShowDate(ref f, w.ResetsAt, brain.DisplayZone);
            return Mark(f, now);
        }
        switch (mode)
        {
            case Screen.Landed:
                f.Head = "RESET LANDED!";
                f.Big = "100%";
                f.Fraction = 1;
                f.Foot = Outcome();
                ShowDate(ref f, brain.LandedAt, brain.DisplayZone);
                break;
            case Screen.Refill:
                f.Head = brain.RefilledWeek ? "WEEKLY REFILL" : "5H REFILLED";
                f.Big = "100%";
                f.Fraction = 1;
                var next = (brain.RefilledWeek ? current?.Weekly : current?.FiveHour)?.ResetsAt;
                if (next > now) ShowDate(ref f, next, brain.DisplayZone);
                f.Foot = next > now ? Pick("다음 리셋 예정", "NEXT RESET") :
                    Pick("사용량 감소 확인", "USAGE DROP CONFIRMED");
                break;
            case Screen.Watch:
                WatchFace(ref f, data.Window, now, brain.DisplayZone);
                break;
            case Screen.Forecast:
                f.Head = "FORECAST 24H";
                f.Big = data.Probability24 is int p ? p + "%" : "--";
                f.Fraction = (data.Probability24 ?? 0) / 100.0;
                f.Foot = data.Probability48 is int p48 ? Pick("48시간 확률 ", "48H CHANCE ") + p48 + "%" :
                    Pick("앞으로 24시간", "NEXT 24 HOURS");
                break;
            case Screen.NoSignal:
                f.Head = "NO SIGNAL";
                f.Foot = status == PersonalStatus.NeedCli ? Pick("CODEX CLI 필요", "CODEX CLI REQUIRED") :
                    Pick("데이터 대기 중", "WAITING FOR DATA");
                break;
            default:
                var window = current?.FiveHour ?? current?.Weekly;
                bool week = current?.FiveHour == null;
                f.Head = "LOADING" + new string('.', 3 - (int)(Math.Min(3000, elapsed - dots) / 1000 % 3));
                if (window?.Remaining(now) is TimeSpan left)
                {
                    f.Fraction = Math.Max(0, 1 - left.TotalMinutes / (week ? 10080 : 300));
                    f.Big = (int)(100 * f.Fraction) + "%";
                    f.Foot = (week ? Pick("주간", "WEEKLY") : Pick("5시간", "5H")) +
                        Pick(" 리셋까지 ", " RESET IN ") + Remaining(left);
                    if (left == TimeSpan.Zero) f.Foot = Pick("리셋 확인 중", "CHECKING RESET");
                }
                else
                {
                    f.Head = "ON AIR";
                    f.Big = window == null ? "--" : (100 - window.UsedPercent) + "%";
                    f.Foot = status == PersonalStatus.NeedCli ? Pick("CODEX CLI 필요", "CODEX CLI REQUIRED") :
                        window != null ? Pick("남은 한도", "LIMIT REMAINING") : Pick("데이터 대기 중", "WAITING FOR DATA");
                }
                break;
        }

        if (Public(mode) && elapsed / 5000 % 2 == 1) f.Foot = Notify.Source;
        else if (site.Announcement is string report) f.Foot = Pick("OTR 발표 ", "OTR REPORT ") + report;
        else if (noticeLine != null && mode != Screen.Landed) f.Foot = noticeLine;
        else if (!Public(mode) && (brain.ShortUnknown || brain.WeekUnknown))
            f.Foot = (brain.ShortUnknown ? Pick("5시간", "5H") : Pick("주간", "WEEKLY")) +
                Pick(" 리셋 미확인", " RESET UNVERIFIED");
        return Mark(f, now);
    }
}
