using System;
using System.IO;
using ResetCast.Sources;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    private static void GlobalChecks()
    {
        var now = new DateTimeOffset(2026, 12, 14, 1, 1, 0, TimeSpan.Zero);
        string Read(string file) => File.ReadAllText(Path.Combine(FixtureDirectory(), "cr_" + file + ".json"));
        object reset = J.Parse(Read("push_latest"));
        object watch = J.Parse(Read("push_latest_watch.synthetic"));
        object forecast = J.Parse(Read("forecast"));
        object status = J.Parse(Read("status"));
        const ResetFeed push = ResetFeed.Push, fc = ResetFeed.Forecast, svc = ResetFeed.Status;
        var empty = new GlobalState();
        var first = ResetParser.Apply(empty, push, reset, now);
        Require(first.Confirmed && !ResetParser.Apply(first, push, reset, now).Confirmed, "push dedup");
        var baseline = ResetParser.Apply(empty, fc, forecast, now);
        Require(!baseline.Confirmed && baseline.Probability24 == 12 && baseline.Probability48 == 23 &&
                !baseline.Hot(now) && baseline.MedianDays == 2.6, "forecast baseline");
        var changed = ResetParser.Apply(baseline, fc,
            J.Parse("{\"last_reset_at\":\"2026-12-14T01:00:00Z\"}"), now);
        Require(changed.Confirmed && !ResetParser.Apply(changed, fc, forecast, now).Confirmed, "reset time");
        var old = ResetParser.Apply(empty, fc, J.Parse("{\"last_reset_at\":\"2026-12-01T00:00:00Z\"}"), now);
        var pushFirst = ResetParser.Apply(old, push, reset, now);
        var forecastFirst = ResetParser.Apply(old, fc, forecast, now);
        Require(!ResetParser.Apply(pushFirst, fc, forecast, now).Confirmed &&
                !ResetParser.Apply(forecastFirst, push, reset, now).Confirmed, "cross-feed dedup");
        var high = ResetParser.Apply(baseline, fc, J.Parse("{\"probabilities\":{\"rounded_24h\":100}}"), now);
        Require(high.Hot(now) && !high.Confirmed && !high.Watch(now), "probability");

        var pending = ResetParser.Apply(empty, push, watch, now);
        Require(!pending.Watch(now) && !pending.Confirmed, "watch pending");
        string active = "{\"latest_alert\":{\"kind\":\"watch\",\"id\":\"9999999999999999999\",\"state\":\"active\"}}";
        var live = ResetParser.Apply(pending, fc, J.Parse(active), now);
        Require(live.Watch(now) && live.Hot(now) && !live.Confirmed, "watch active");
        var expired = ResetParser.Apply(live, fc, J.Parse(active.Replace("active", "expired")), now);
        Require(!expired.Watch(now) && !expired.Confirmed && !ResetParser.Apply(expired, fc,
                J.Parse(active), now).Watch(now), "watch expired");
        var html = File.ReadAllText(Path.Combine(FixtureDirectory(), "otr_hero_snippet.html"));
        Require(Fallbacks.Announcement(html, now) != null &&
                Fallbacks.Announcement(html, now.AddDays(-3)) == null &&
                Fallbacks.Announcement(html.Replace("data-last-id", "other"), now) == null &&
                Fallbacks.Announcement(html.Replace("cx-hero", "other"), now) == null, "fallback report");
        var official = ResetParser.Apply(empty, fc,
            J.Parse("{\"official_signal\":{\"window\":{\"target_at\":\"2026-12-14T02:00:00Z\"}}}"), now);
        Require(official.Watch(now) && official.Window?.Target?.Hour == 2, "official signal");
        Require(!ResetParser.Apply(official, fc, J.Parse("{\"official_signal\":null}"), now).Watch(now),
                "signal removed");
        Require(!ResetParser.Apply(live, push, reset, now).Watch(now), "watch reset");
        var service = ResetParser.Apply(empty, svc, status, now);
        Require(service.ServiceBadge(now) && !service.ServiceBadge(now.AddMinutes(30)), "SVC");
        var surface = J.Parse("{\"degraded\":false,\"surfaces\":[{\"id\":\"cli\",\"status\":\"partial_outage\"}]}");
        Require(ResetParser.Apply(empty, svc, surface, now).ServiceBadge(now), "CLI outage");
        foreach (var feed in new[] { push, fc, svc })
        {
            var stale = ResetParser.Apply(empty, feed, feed == push ? reset : feed == fc ? forecast : status,
                                        now, now.AddMinutes(-30).ToString("o"));
            Require(stale.Stale(feed, now) && !stale.Confirmed, "stale header");
        }
        Require(ResetParser.Apply(empty, fc, forecast, now.AddMinutes(31)).Stale(fc, now.AddMinutes(31)),
                "stale forecast");
        ScheduleChecks(false);
        ScheduleChecks(true);
        NotificationDay();
    }

    private static void ScheduleChecks(bool hot)
    {
        var timer = new ResetSchedule();
        var elapsed = TimeSpan.Zero;
        var last = TimeSpan.FromMinutes(-1);
        int pushes = 0, forecasts = 0, statuses = 0;
        while (elapsed < TimeSpan.FromDays(1))
        {
            var delay = timer.Next(elapsed, hot, out var feed);
            if (delay > TimeSpan.Zero) { elapsed += delay; continue; }
            Require((elapsed - last).TotalSeconds >= 60, "site rate");
            if (feed == ResetFeed.Push) pushes++;
            if (feed == ResetFeed.Forecast) forecasts++;
            if (feed == ResetFeed.Status) statuses++;
            timer.Sent(feed, elapsed, false);
            last = elapsed;
        }
        int count = pushes + forecasts + statuses;
        Require(pushes >= 23 * 24 && forecasts >= 3 * 24 && statuses >= 5 * 24 &&
            count <= (hot ? 60 : 48) * 24, "24-hour request budget");
        timer.Sent(ResetFeed.Push, elapsed, true);
        Require(timer.Next(elapsed, hot, out var next).TotalSeconds == 60 && next == ResetFeed.Forecast,
                "forecast priority");
    }

    // 전날 기록으로 시작해 한 번의 리셋, 두 번의 앱 재시작과 예보 기준 재진입을 재현합니다.
    private static void NotificationDay()
    {
        var day = new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);
        var state = new IniFile();
        int forecasts = 0, landed = 0;
        bool Show(Notice notice, string text)
        {
            if (notice == Notice.Forecast) forecasts++;
            else if (notice == Notice.Landed) landed++;
            else throw new InvalidDataException("unexpected daily notification: " + notice);
            return true;
        }
        var brain = new Brain(state, null, day, Show);
        var data = new GlobalState();
        for (int minute = 0; minute < 1440; minute++)
        {
            var now = day.AddMinutes(minute);
            if (minute is 360 or 1080)
            {
                brain = new Brain(state, null, now, Show);
                data = new GlobalState();
            }
            bool first = minute < 720;
            string id = first ? "prior" : "next";
            string at = first ? "2026-12-13T12:00:00Z" : "2026-12-14T12:00:00Z";
            var feed = minute % 10 == 1 ? ResetFeed.Forecast : ResetFeed.Push;
            string body = feed == ResetFeed.Push ?
                "{\"alert\":{\"id\":\"" + id + "\",\"kind\":\"reset\",\"at\":\"" + at + "\"}}" :
                "{\"last_reset_at\":\"" + at + "\",\"probabilities\":{\"rounded_24h\":" +
                    (minute % 20 == 1 ? "70" : "69") + "}}";
            data = ResetParser.Apply(data, feed, J.Parse(body), now);
            brain.Global(feed, data, now);
            brain.Tick(now);
        }
        Require(forecasts == 2 && landed == 1, "two forecast cycles, one reset across restarts");
    }
}
