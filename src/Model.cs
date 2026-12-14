using System;

namespace ResetCast;

internal enum ResetFeed { Push, Forecast, Status, Report }

// 수신 시마다 복사한 뒤 게시합니다. 화면에서 읽는 동안에는 변경되지 않습니다.
internal sealed class GlobalState
{
    internal DateTimeOffset PushUntil, ForecastUntil, StatusUntil;
    internal string AlertId, Kind, ResetId;
    internal DateTimeOffset? LastResetAt, ResetAt;
    internal bool Confirmed;

    internal int? Probability24, Probability48, StartHour, EndHour;
    internal double? AgeDays, MedianDays, WaitShare;
    internal string Confidence;
    internal bool Degraded;

    internal string WatchId, ExpiredId;
    internal bool Official;
    internal AlertWindow Window;

    internal GlobalState Copy() => (GlobalState)MemberwiseClone();

    internal bool Stale(ResetFeed feed, DateTimeOffset now) => now >= (feed switch
    {
        ResetFeed.Push => PushUntil,
        ResetFeed.Forecast => ForecastUntil,
        _ => StatusUntil
    });

    internal bool Watch(DateTimeOffset now) =>
        now < ForecastUntil && !(Window?.End <= now) && !(Window?.Start > Window?.End) && (Official ||
            (now < PushUntil && Kind == "watch" && WatchId != null && WatchId == AlertId));

    internal bool ServiceBadge(DateTimeOffset now) => now < StatusUntil && Degraded;

    internal bool Hot(DateTimeOffset now) => now < ForecastUntil &&
        (Watch(now) || Probability24 >= 40 || InWindow(now));

    internal bool InWindow(DateTimeOffset now)
    {
        int hour = now.UtcDateTime.Hour;
        return StartHour < EndHour ? hour >= StartHour && hour < EndHour :
               StartHour > EndHour && (hour >= StartHour || hour < EndHour);
    }
}

internal sealed class AlertWindow
{
    internal string Label, TimeZone, TargetKind;
    internal DateTimeOffset? Start, End, Target;
}

internal sealed class PersonalState
{
#if EXTRAS
    internal bool ViaWham;
#endif
    internal Window FiveHour, Weekly;
    internal string ReachedType;
    internal bool? OrdinaryUsageAllowed;
    internal int? AvailableCount;
    internal Credit[] Credits;
}

internal sealed class Window
{
    internal int UsedPercent;
    internal DateTimeOffset? ResetsAt;

    internal TimeSpan? Remaining(DateTimeOffset now)
    {
        if (ResetsAt == null) return null;
        return ResetsAt > now ? ResetsAt.Value - now : TimeSpan.Zero;
    }
}

internal sealed class Credit
{
    internal string Id, Status;
    internal DateTimeOffset? GrantedAt, ExpiresAt;
}
