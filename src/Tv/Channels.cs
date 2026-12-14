using System;
using System.Globalization;
using ResetCast.Sources;
using static ResetCast.Tv.Renderer;

namespace ResetCast.Tv;

internal sealed partial class TvWindow
{
    private static bool Public(Screen mode) => mode is Screen.Forecast or Screen.Watch or Screen.Landed;
    private static string Local(DateTimeOffset? at) => at?.ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);
    private static string Remaining(TimeSpan span)
    {
        int m = (int)Math.Max(0, Math.Ceiling(span.TotalMinutes));
        return m >= 1440 ? m / 1440 + "D " + m % 1440 / 60 + "H" : $"{m / 60:00}:{m % 60:00}";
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
        if (status == PersonalStatus.Loading) return "CHECKING YOUR LIMITS";
        if (status != PersonalStatus.Ready) return "PERSONAL UNVERIFIED";
        bool five = current.FiveHour?.UsedPercent < before?.FiveHour?.UsedPercent;
        bool week = current.Weekly?.UsedPercent < before?.Weekly?.UsedPercent;
        if (five || week) return (five && week ? "5H + WEEKLY" : five ? "5H" : "WEEKLY") + " USAGE DOWN";
        if (before == null || current.FiveHour == null && current.Weekly == null ||
            current.FiveHour?.UsedPercent != before.FiveHour?.UsedPercent ||
            current.Weekly?.UsedPercent != before.Weekly?.UsedPercent) return "GLOBAL RESET CONFIRMED";
        return "YOUR USAGE UNCHANGED";
    }

    private Frame Compose(DateTimeOffset now, long elapsed)
    {
        var data = brain.GlobalData;
        var mode = page switch { 1 or 3 => Screen.OnAir, 2 => Screen.Forecast, _ => brain.Mode };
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
        if (page == 3)
        {
            var w = current?.FiveHour ?? current?.Weekly;
            f.Head = current?.FiveHour == null ? "WEEKLY LEFT" : "5H LEFT";
            f.Big = w == null ? "--" : (100 - w.UsedPercent) + "%";
            f.Fraction = w == null ? 0 : 1 - w.UsedPercent / 100.0;
            f.Foot = w == null ? status == PersonalStatus.NeedCli ? "CODEX CLI REQUIRED" : "NO LIMIT DATA" :
                (current.FiveHour != null && current.Weekly != null ? "WEEK " + (100-current.Weekly.UsedPercent) + "% LEFT  " : "") +
                (current.AvailableCount is int n ? "CREDITS " + n : "RESET " + Local(w.ResetsAt));
            return Mark(f, now);
        }
        switch (mode)
        {
            case Screen.Landed:
                f.Head = "RESET LANDED!";
                f.Big = "100%";
                f.Fraction = 1;
                f.Foot = Outcome();
                break;
            case Screen.Refill:
                f.Head = brain.RefilledWeek ? "WEEKLY REFILL" : "5H REFILLED";
                f.Big = "100%";
                f.Fraction = 1;
                var next = (brain.RefilledWeek ? current?.Weekly : current?.FiveHour)?.ResetsAt;
                f.Foot = next > now ? "NEXT RESET " + Local(next) : "USAGE DROP CONFIRMED";
                break;
            case Screen.Watch:
                f.Head = "! RESET WATCH";
                var w = data.Window;
                var end = w?.End ?? w?.Target;
                var to = w?.Start > now ? w.Start : end;
                f.Big = to > now ? Remaining(to.Value - now) : "--:--";
                if (w?.Start < end)
                    f.Fraction = Math.Min(1, Math.Max(0, (now-w.Start.Value).TotalSeconds / (end.Value-w.Start.Value).TotalSeconds));
                f.Foot = w?.Start < end ? "WINDOW " + Local(w.Start) + "-" + Local(end) :
                    to > now ? "LOCAL " + Local(to) : "AWAITING CONFIRMATION";
                break;
            case Screen.Forecast:
                f.Head = "FORECAST 24H";
                f.Big = data.Probability24 is int p ? p + "%" : "--";
                f.Fraction = (data.Probability24 ?? 0) / 100.0;
                f.Foot = data.Probability48 is int p48 ? "48H CHANCE " + p48 + "%" : "NEXT 24 HOURS";
                break;
            case Screen.NoSignal:
                f.Head = "NO SIGNAL";
                f.Foot = status == PersonalStatus.NeedCli ? "CODEX CLI REQUIRED" : "WAITING FOR DATA";
                break;
            default:
                var window = current?.FiveHour ?? current?.Weekly;
                bool week = current?.FiveHour == null;
                f.Head = "LOADING" + new string('.', 3 - (int)(Math.Min(3000, elapsed - dots) / 1000 % 3));
                if (window?.Remaining(now) is TimeSpan left)
                {
                    f.Fraction = Math.Max(0, 1 - left.TotalMinutes / (week ? 10080 : 300));
                    f.Big = (int)(100 * f.Fraction) + "%";
                    f.Foot = (week ? "WEEKLY" : "5H") + " RESET IN " + Remaining(left);
                    if (left == TimeSpan.Zero) f.Foot = "CHECKING RESET";
                }
                else
                {
                    f.Head = "ON AIR";
                    f.Big = window == null ? "--" : (100 - window.UsedPercent) + "%";
                    f.Foot = status == PersonalStatus.NeedCli ? "CODEX CLI REQUIRED" :
                        window != null ? "LIMIT REMAINING" : "WAITING FOR DATA";
                }
                break;
        }

        if (Public(mode) && elapsed / 5000 % 2 == 1) f.Foot = Notify.Source;
        else if (site.Announcement is string report) f.Foot = "OTR REPORT " + report;
        else if (noticeLine != null && mode != Screen.Landed) f.Foot = noticeLine;
        else if (!Public(mode) && (brain.ShortUnknown || brain.WeekUnknown))
            f.Foot = (brain.ShortUnknown ? "5H" : "WEEKLY") + " RESET UNVERIFIED";
        return Mark(f, now);
    }
}
