using System;
using System.Collections.Generic;

namespace ResetCast.Sources;

internal static class RateLimits
{
    internal static int Integer(object value, int max)
    {
        if (value is double n && n >= 0 && n <= max && Math.Truncate(n) == n) return (int)n;
        throw new FormatException();
    }

    internal static DateTimeOffset? Unix(object value)
    {
        if (value == null) return null;
        if (value is double n && n >= -62135596800 && n <= 253402300799 && Math.Truncate(n) == n)
            return DateTimeOffset.FromUnixTimeSeconds((long)n);
        throw new FormatException();
    }

    internal static PersonalState Read(object result)
    {
        var limits = J.Get(result, "rateLimitsByLimitId.codex") ?? J.Get(result, "rateLimits");
        var state = Snapshot(limits);
        state.OrdinaryUsageAllowed = J.Get(result, "ordinaryUsageAllowed") as bool?;
        var summary = J.Get(result, "rateLimitResetCredits");
        if (summary == null) return state;
        state.AvailableCount = Integer(J.Get(summary, "availableCount"), int.MaxValue);
        // 상세 목록이 생략되거나 일부만 올 수 있어 보유 수량은 목록 길이로 추정하지 않습니다.
        if (J.Get(summary, "credits") is List<object> rows)
        {
            state.Credits = new Credit[rows.Count];
            for (int i = 0; i < rows.Count; i++)
                state.Credits[i] = new Credit
                {
                    Id = J.Get(rows[i], "id") as string,
                    GrantedAt = Unix(J.Get(rows[i], "grantedAt")),
                    Status = J.Get(rows[i], "status") as string,
                    ExpiresAt = Unix(J.Get(rows[i], "expiresAt"))
                };
        }
        return state;
    }

    internal static PersonalState Update(object limits, PersonalState previous)
    {
        var state = Snapshot(limits);
        // updated 알림에는 크레딧과 사용 허용 여부가 없습니다.
        state.AvailableCount = previous?.AvailableCount;
        state.Credits = previous?.Credits;
        return state;
    }

    private static PersonalState Snapshot(object limits)
    {
        if (!(limits is Dictionary<string, object>) || J.Get(limits, "limitId") is not (null or "codex"))
            throw new FormatException();
        var state = new PersonalState { ReachedType = J.Get(limits, "rateLimitReachedType") as string };
        Add(state, J.Get(limits, "primary"));
        Add(state, J.Get(limits, "secondary"));
        return state;
    }

    private static void Add(PersonalState state, object value)
    {
        if (!(J.Get(value, "windowDurationMins") is double minutes) || minutes is not (300 or 10080))
            return;
        var window = new Window
        {
            UsedPercent = Integer(J.Get(value, "usedPercent"), 100),
            ResetsAt = Unix(J.Get(value, "resetsAt"))
        };
        if (minutes == 300 && state.FiveHour == null) state.FiveHour = window;
        else if (minutes == 10080 && state.Weekly == null) state.Weekly = window;
        else throw new FormatException();
    }
}
