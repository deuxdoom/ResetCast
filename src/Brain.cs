using System;
using System.Globalization;
using System.IO;

namespace ResetCast;

internal enum Screen { NoSignal, OnAir, Forecast, Refill, Watch, Landed, Clock }
internal enum Notice { Landed, Away, Watch, Change, Soon, Forecast, Before, Refill, Spare, Grant, Expire }

// 입력과 시간 경과를 UI 스레드에서 차례로 처리합니다. 판정 시각은 호출자가 공급합니다.
internal sealed partial class Brain
{
    private readonly IniFile state, config;
    private readonly Log log;
    private readonly Func<Notice, string, bool> show;
    private readonly bool firstRun;
    internal bool ForecastAlerts { get; set; }
    internal int Threshold { get; set; }
    private readonly DateTimeOffset started;
    private GlobalState global = new GlobalState();
    private DateTimeOffset landedSince, refillSince, watchSince, resumed, next;
    private bool refresh;

    internal Screen Mode { get; private set; }
    internal bool WatchPriority { get; private set; }
    internal DateTimeOffset? LandedAt { get; private set; }
    internal TimeZoneInfo DisplayZone { get; set; }
    internal Action RequestRead;
    internal GlobalState GlobalData => global;

    internal Brain(Settings settings, DateTimeOffset start, Func<Notice, string, bool> show)
        : this(settings?.State ?? new IniFile(), settings?.Config, start, show) => log = settings?.Log;

    internal Brain(IniFile state, IniFile config, DateTimeOffset start, Func<Notice, string, bool> show)
    {
        this.state = state;
        this.config = config;
        firstRun = state["ResetCursor"] == null;
        this.show = show;
        started = start;
        ForecastAlerts = config?.Enabled("ForecastAlerts") ?? true;
        Threshold = int.TryParse(config?["ForecastThreshold"], out int n) && n > 0 && n <= 100 ? n : 70;
    }

    private bool Send(string key, Notice type, string text)
    {
        if (state[key] != null || !show(type, text)) return false;
        state.Remember(key);
        return true;
    }

    private void At(DateTimeOffset? due, DateTimeOffset now)
    {
        if (due > now && due < next) next = due.Value;
    }

    internal void Acknowledge() => landedSince = refillSince = default;
    internal void Resume(DateTimeOffset now) => resumed = now;

    private bool Active(ref DateTimeOffset since, DateTimeOffset now)
    {
        if (since == default) return false;
        int seconds = Settings.ChannelSeconds(config);
        if (seconds == 0) return true;
        var until = since.AddSeconds(seconds);
        if (now >= until) { since = default; return false; }
        At(until, now);
        return true;
    }

    internal DateTimeOffset Tick(DateTimeOffset now)
    {
        next = DateTimeOffset.MaxValue;
        At(global.PushUntil, now);
        At(global.ForecastUntil, now);
        At(global.StatusUntil, now);
        bool landed = Active(ref landedSince, now);
        bool refill = Active(ref refillSince, now);
        bool forecast = global.ForecastUntil > now;
        bool signal = forecast || global.PushUntil > now || global.StatusUntil > now || personal != null;
        if (forecast && global.StartHour != null && global.EndHour != null)
            At(DateTimeOffset.FromUnixTimeSeconds((now.ToUnixTimeSeconds() / 3600 + 1) * 3600), now);
        Mode = landed ? Screen.Landed :
               global.Watch(now) ? Screen.Watch :
               refill ? Screen.Refill :
               forecast && (global.Probability24 >= Threshold || global.InWindow(now)) ? Screen.Forecast :
               signal ? Screen.OnAir : Screen.NoSignal;

        if (global.Watch(now)) Watch(now);
        else watchSince = default;
        WatchPriority = Active(ref watchSince, now);
        if (Mode == Screen.Forecast && ForecastAlerts && global.Probability24 >= Threshold &&
                 !(global.LastResetAt < global.ResetAt))
        {
            string cycle = Stamp(global.LastResetAt ?? global.ResetAt);
            Send("forecast:" + cycle, Notice.Forecast, Voice.Forecast(global, now));
        }
        PersonalTimers(now);
        if (refresh)
        {
            refresh = false;
            RequestRead?.Invoke();
        }
        try { state.Save(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log?.Write(LogEvent.StateError);
        }
        return next;
    }

    private static string Stamp(DateTimeOffset? time) =>
        time?.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture) ?? "-";

    // 상태 파일의 키에는 외부 ID의 구분자나 줄바꿈을 허용하지 않습니다.
    private static string Key(string id)
    {
        if (string.IsNullOrEmpty(id)) return "-";
        if (id.Length > 100 || id.Trim() != id || id.IndexOfAny(new[] { '\r', '\n', '=', ':' }) >= 0) return Hash(id);
        return id;
    }

    private static string Hash(string value)
    {
        ulong n = 14695981039346656037;
        foreach (char c in value) n = unchecked((n ^ c) * 1099511628211);
        return n.ToString("x16", CultureInfo.InvariantCulture);
    }

    internal void Global(ResetFeed feed, GlobalState data, DateTimeOffset now)
    {
        if (data == null) return;
        global = data;
        if (feed == ResetFeed.Status || data.Stale(feed, now)) return;

        bool push = feed == ResetFeed.Push;
        var at = push ? data.ResetAt : data.LastResetAt;
        if (push && data.Kind != "reset" || !push && at == null)
        {
            if (push && state["ResetCursor"] == null) state["ResetCursor"] = "-";
            return;
        }

        string time = Stamp(at);
        string id = Key(push || at == data.ResetAt ? data.ResetId : null);
        if (id == "-") id = time;
        string cursor = state["ResetCursor"];
        string prior = state["ResetTime"];
        if (cursor == id || prior == time && at != null ||
            at != null && long.TryParse(prior, out long last) && at.Value.ToUnixTimeSeconds() < last) return;

        bool historical = at == null ? cursor == null : at < started && firstRun;
        bool away = at <= resumed || at < started;
        // 첫 forecast는 push와 달리 과거 last_reset_at만 포함할 수 있습니다.
        if (!push && !data.Confirmed && prior == null && at < started) historical = true;
        if (!historical && !(away && now - at > TimeSpan.FromHours(12)))
        {
            string key = "reset:" + id;
            if (state[key] == null)
            {
                if (!Send(key, away ? Notice.Away : Notice.Landed, Voice.Landed(away))) return;
                LandedAt = at;
                landedSince = now;
                refillSince = default;
                personal = null;
                readAfter = now;
                refresh = true;
            }
        }
        state["ResetCursor"] = id;
        state["ResetTime"] = time;
    }

    private void Watch(DateTimeOffset now)
    {
        var w = global.Window;
        At(w?.End, now);
        string id = Key(global.WatchId ?? "signal");
        string window = Hash(Stamp(w?.Start) + "/" + Stamp(w?.End) + "/" + Stamp(w?.Target) +
            "/" + w?.TargetKind + "/" + (w?.Start == null && w?.End == null && w?.Target == null ? w?.Label : ""));
        string key = "watch:" + id + ":" + window;
        bool changed = state["WatchCursor"] == id;
        if (state[key] == null && Send(key, changed ? Notice.Change : Notice.Watch, Voice.Watch(w, changed, DisplayZone)))
        {
            watchSince = now;
            state["WatchCursor"] = id;
        }
        if (!global.Official || !(w?.Start > now)) return;
        var alert = w.Start.Value.AddMinutes(-10);
        At(alert, now);
        if (now >= alert && state[key] != null &&
            Send("soon:" + id + ":" + Stamp(w.Start), Notice.Soon, Voice.Soon(w.Start.Value, now)))
            watchSince = now;
    }
}
