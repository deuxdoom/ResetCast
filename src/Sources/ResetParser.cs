using System;
using System.Collections.Generic;
using System.Globalization;

namespace ResetCast.Sources;

internal static class ResetParser
{
    private static DateTimeOffset? Time(object value)
    {
        if (value is string s && s.Length >= 19 && s[10] == 'T' &&
            (s.EndsWith("Z", StringComparison.Ordinal) || s.LastIndexOf('+') > 10 || s.LastIndexOf('-') > 10) &&
            DateTimeOffset.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var result))
            return result;
        return null;
    }

    private static int? Number(object json, string path, int max)
    {
        if (J.Get(json, path) is double n && n >= 0 && n <= max && n == Math.Truncate(n)) return (int)n;
        return null;
    }

    // 없는 시각은 ID로 판정할 수 있지만 잘못됐거나 미래인 시각은 기준선으로 저장하지 않습니다.
    private static DateTimeOffset? ResetTime(object raw, DateTimeOffset now)
    {
        if (raw == null) return null;
        var at = Time(raw);
        if (at == null || at > now) throw new FormatException();
        return at;
    }

    // 오래된 응답은 해당 경로만 stale로 표시합니다. 확정 ID나 예고 상태는 덮어쓰지 않습니다.
    internal static GlobalState Apply(GlobalState previous, ResetFeed feed, object json,
                                      DateTimeOffset now, string published = null)
    {
        if (!(json is Dictionary<string, object> map)) throw new FormatException();
        var next = previous.Copy();
        next.Confirmed = false;
        DateTimeOffset oldest = now;
        void Include(object raw)
        {
            if (raw == null) return;
            var at = Time(raw) ?? DateTimeOffset.MinValue;
            if (at < oldest) oldest = at;
        }
        Include(published);
        Include(J.Get(json, "updated_at"));
        if (feed == ResetFeed.Status) Include(J.Get(json, "checked_at"));
        DateTimeOffset until = oldest.AddMinutes(30);
        switch (feed)
        {
            case ResetFeed.Push:
                next.PushUntil = until;
                if (until > now) Push(next, map, now);
                break;
            case ResetFeed.Forecast:
                next.ForecastUntil = until;
                if (until > now) Forecast(next, map, now);
                break;
            case ResetFeed.Status:
                next.StatusUntil = until;
                if (until > now) next.Degraded = Service(json);
                break;
        }
        return next;
    }

    private static void Push(GlobalState state, Dictionary<string, object> map, DateTimeOffset now)
    {
        if (!map.TryGetValue("alert", out object alert)) throw new FormatException();
        if (alert == null)
        {
            state.Kind = state.AlertId = null;
            return;
        }
        string id = J.Get(alert, "id") as string;
        string kind = J.Get(alert, "kind") as string;
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(kind)) throw new FormatException();
        var at = kind == "reset" ? ResetTime(J.Get(alert, "at"), now) : null;
        if (kind == "reset" && (at < state.ResetAt || at < state.LastResetAt)) return;
        state.AlertId = id;
        state.Kind = kind;
        if (kind != "reset" || id == state.ResetId) return;

        state.Confirmed = at == null || at != state.ResetAt;
        state.ResetId = id;
        state.ResetAt = at;
        if (state.Confirmed && (at == null || at != state.LastResetAt))
        {
            // 직전 주기의 높은 확률을 새 주기의 예보로 재사용하지 않습니다.
            state.ForecastUntil = default;
            state.Probability24 = state.Probability48 = null;
        }
        ClearWatch(state);
    }

    private static void Forecast(GlobalState state, Dictionary<string, object> map, DateTimeOffset now)
    {
        var at = ResetTime(J.Get(map, "last_reset_at"), now);
        var prior = state.LastResetAt;
        if (at < prior || at < state.ResetAt)
        {
            state.ForecastUntil = default;
            return;
        }
        state.Probability24 = Number(map, "probabilities.rounded_24h", 100);
        state.Probability48 = Number(map, "probabilities.rounded_48h", 100);
        state.AgeDays = J.Get(map, "age_days") as double?;
        state.Confidence = J.Get(map, "confidence") as string;
        state.MedianDays = J.Get(map, "cadence.recent_median_days") as double?;
        state.WaitShare = J.Get(map, "wait_comparison.shorter_share") as double?;
        state.StartHour = state.EndHour = null;
        if (J.Get(map, "time_window.timezone") is null or "UTC")
        {
            state.StartHour = Number(map, "time_window.start_hour", 23);
            state.EndHour = Number(map, "time_window.end_hour", 24);
        }

        if (at == null && state.Probability24 == null && !map.ContainsKey("official_signal") &&
            !map.ContainsKey("latest_alert")) throw new FormatException();
        bool advanced = at > prior;
        if (state.LastResetAt == null || advanced) state.LastResetAt = at;
        var latest = J.Get(map, "latest_alert");
        string id = J.Get(latest, "id") as string;
        string phase = J.Get(latest, "state") as string;
        string kind = J.Get(latest, "kind") as string;
        if (advanced)
        {
            // push가 먼저 도착한 한 사건을 forecast에서 시각만 정정했을 수 있습니다.
            bool same = kind == "reset" && id != null && id == state.ResetId && state.ResetAt > prior;
            if (state.ResetAt == null || at > state.ResetAt)
            {
                state.Confirmed = !same;
                state.ResetAt = at;
                state.ResetId = kind == "reset" ? id : null;
            }
            ClearWatch(state);
            return;
        }

        bool present = map.TryGetValue("official_signal", out object signal);
        string watchId = kind == "reset" ? null : id ?? (state.Kind == "watch" ? state.AlertId : null);
        if (phase == "expired" || (phase == "confirmed" && kind == "watch") ||
            (present && signal == null && state.Official))
        {
            ClearWatch(state);
            state.ExpiredId = watchId ?? state.ExpiredId;
            return;
        }
        if (watchId != null && watchId == state.ExpiredId)
        {
            ClearWatch(state);
            return;
        }
        state.Official = signal is Dictionary<string, object>;
        state.WatchId = state.Official || phase == "active" ? watchId : null;
        object window = J.Get(signal, "window") ?? signal ?? J.Get(latest, "window");
        state.Window = (state.Official || state.WatchId != null) && window != null ? new AlertWindow
        {
            Label = J.Get(window, "label") as string,
            TimeZone = J.Get(window, "time_zone") as string,
            TargetKind = J.Get(window, "target_kind") as string,
            Target = Time(J.Get(window, "target_at")),
            Start = Time(J.Get(window, "start_at")),
            End = Time(J.Get(window, "end_at"))
        } : null;
    }

    private static void ClearWatch(GlobalState state)
    {
        if (state.WatchId != null) state.ExpiredId = state.WatchId;
        state.WatchId = null;
        state.Official = false;
        state.Window = null;
    }

    private static bool Impaired(object status) => status is "degraded_performance" or "partial_outage"
        or "major_outage" or "under_maintenance" or "degraded";

    private static bool Service(object json)
    {
        if (J.Get(json, "degraded") is true || Impaired(J.Get(json, "codex"))) return true;
        var surfaces = J.Get(json, "surfaces") as List<object>;
        if (surfaces == null && !(J.Get(json, "degraded") is bool)) throw new FormatException();
        if (surfaces != null)
            foreach (var item in surfaces)
                if (J.Get(item, "id") is "api" or "cli" or "web" or "vscode" or "desktop" &&
                    Impaired(J.Get(item, "status"))) return true;
        return false;
    }
}
