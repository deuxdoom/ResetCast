using System;

namespace ResetCast;

internal enum ResetFeed { Push, Forecast, Status }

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
        now < ForecastUntil && (Official ||
            (now < PushUntil && Kind == "watch" && WatchId != null && WatchId == AlertId));

    internal bool ServiceBadge(DateTimeOffset now) => now < StatusUntil && Degraded;

    internal bool Hot(DateTimeOffset now)
    {
        if (now >= ForecastUntil) return false;
        if (Watch(now) || Probability24 >= 40) return true;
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
