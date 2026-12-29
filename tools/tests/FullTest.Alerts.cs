using System;
using System.Collections.Generic;
using System.IO;
using ResetCast.Sources;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    private static void AlertChecks()
    {
        OutOfOrderChecks();
        AlertDurationChecks();
        var t = new DateTimeOffset(2026, 12, 14, 1, 1, 0, TimeSpan.Zero);
        var events = new List<Notice>();
        var state = new IniFile();
        bool Show(Notice type, string _) { events.Add(type); return true; }
        var brain = new Brain(state, null, t, Show);
        brain.Tick(t);
        Require(brain.Mode == Screen.NoSignal, "empty");
        object Load(string name) => J.Parse(File.ReadAllText(Path.Combine(FixtureDirectory(), "cr_" + name + ".json")));
        const ResetFeed push = ResetFeed.Push, fc = ResetFeed.Forecast;
        var data = new GlobalState();
        void Feed(ResetFeed feed, object json)
        {
            data = ResetParser.Apply(data, feed, json, t);
            brain.Global(feed, data, t);
            brain.Tick(t);
        }
        Feed(push, Load("push_latest"));
        Feed(fc, Load("forecast"));
        Require(events.Count == 0 && brain.Mode == Screen.OnAir &&
            state["reset:" + data.ResetId] == null, "past reset baseline");
        Feed(push, Load("push_latest_watch.synthetic"));
        string watch = "{\"latest_alert\":{\"id\":\"9999999999999999999\",\"kind\":\"watch\",\"state\":\"active\"}," +
            "\"official_signal\":{\"window\":{\"start_at\":\"2026-12-14T01:16:00Z\",\"end_at\":\"2026-12-14T01:22:00Z\"}}}";
        Feed(fc, J.Parse(watch));
        Feed(fc, J.Parse(watch));
        Require(events.Count == 1 && events[0] == Notice.Watch && brain.Mode == Screen.Watch, "active once");
        Feed(fc, J.Parse(watch.Replace("01:22", "01:24")));
        Require(events.Count == 2 && events[1] == Notice.Change && brain.WatchPriority &&
                brain.Tick(t) == t.AddSeconds(15), "watch update");
        Require(brain.Tick(t.AddSeconds(15)) == t.AddMinutes(5) && !brain.WatchPriority,
                "watch rotates before reminder");
        brain.Tick(t.AddMinutes(5));
        brain.Tick(t.AddMinutes(23));
        Require(events.Count == 3 && events[2] == Notice.Soon && brain.Mode == Screen.OnAir, "watch expiry");

        t = t.AddMinutes(24);
        string reset = "{\"alert\":{\"id\":\"next\",\"kind\":\"reset\",\"at\":\"2026-12-14T01:25:00Z\"}}";
        Feed(fc, J.Parse(watch.Replace("01:22", "01:30")));
        Feed(push, J.Parse(reset));
        Require(brain.Mode == Screen.Landed && events[events.Count - 1] == Notice.Landed, "watch to landed");
        brain.Tick(t.AddMinutes(30));
        Require(brain.Mode == Screen.NoSignal, "landed expiry");
        events.Clear();
        brain = new Brain(state, null, t.AddSeconds(1), Show);
        data = new GlobalState();
        Feed(push, J.Parse(reset));
        Require(events.Count == 0 && brain.Mode != Screen.Landed, "restart");
        t = t.AddHours(2);
        brain.Resume(t);
        Feed(push, J.Parse(reset.Replace("next", "away").Replace("01:25", "02:00")));
        Feed(push, J.Parse(reset.Replace("next", "away").Replace("01:25", "02:00")));
        Require(events.Count == 1 && events[0] == Notice.Away, "resume");
        brain.Acknowledge();
        brain.Tick(t);
        Require(brain.Mode == Screen.OnAir, "dismiss");
        t = t.AddHours(14);
        brain.Resume(t);
        Feed(push, J.Parse(reset.Replace("next", "old").Replace("01:25", "03:30")));
        Require(events.Count == 1 && brain.Mode != Screen.Landed, "too old");

        events.Clear();
        string probability = "{\"probabilities\":{\"rounded_24h\":69}}";
        Feed(fc, J.Parse(probability));
        Require(events.Count == 0, "below threshold");
        Feed(fc, J.Parse(probability.Replace("69", "70")));
        Feed(fc, J.Parse(probability));
        Feed(fc, J.Parse(probability.Replace("69", "95")));
        Require(brain.Mode == Screen.Forecast && events.Count == 1 && events[0] == Notice.Forecast, "cycle");
        brain = new Brain(state, null, t, (_, __) => false);
        var latest = J.Parse(reset.Replace("next", "fail").Replace("01:25", "17:25"));
        Feed(push, latest);
        Require(state["reset:fail"] == null, "undelivered");
        brain = new Brain(state, null, t, Show);
        Feed(push, latest);
        Require(state["reset:fail"] != null, "redelivered");
    }

    private static void AlertDurationChecks()
    {
        var t = new DateTimeOffset(2026, 12, 29, 1, 20, 0, TimeSpan.Zero);
        foreach (int seconds in new[] { 0, 10, 15, 30, 60 })
        {
            var config = new IniFile { ["ChannelSeconds"] = seconds.ToString() };
            int shown = 0, reads = 0;
            var brain = new Brain(new IniFile(), config, t.AddMinutes(-1), (_, _) => { shown++; return true; });
            brain.RequestRead = () => reads++;
            var watch = new GlobalState
            {
                Official = true, WatchId = "watch", ForecastUntil = t.AddMinutes(30),
                Window = new AlertWindow { Start = t.AddHours(-1), End = t.AddHours(28) }
            };
            brain.Global(ResetFeed.Forecast, watch, t);
            var due = seconds == 0 ? watch.ForecastUntil : t.AddSeconds(seconds);
            Require(brain.Tick(t) == due && brain.WatchPriority, "first watch interval");
            brain.Global(ResetFeed.Forecast, watch.Copy(), t.AddSeconds(2));
            Require(brain.Tick(t.AddSeconds(2)) == due && shown == 1, "duplicate does not extend watch");
            brain.Tick(due.AddMilliseconds(-1));
            Require(brain.WatchPriority, "full watch dwell");
            brain.Tick(due);
            Require(!brain.WatchPriority && brain.Mode == (seconds == 0 ? Screen.NoSignal : Screen.Watch),
                "watch remains eligible until expiry");

            var at = t.AddHours(1);
            var reset = new GlobalState { Kind = "reset", ResetAt = at, ResetId = "next", PushUntil = at.AddMinutes(30) };
            brain.Global(ResetFeed.Push, reset, at);
            due = seconds == 0 ? reset.PushUntil : at.AddSeconds(seconds);
            Require(brain.Tick(at) == due && brain.LandedAt == at && brain.Mode == Screen.Landed, "reset interval");
            brain.Global(ResetFeed.Push, reset, at.AddSeconds(3));
            brain.Tick(due.AddMilliseconds(-1));
            Require(brain.Mode == Screen.Landed && reads == 1 && shown == 2, "one alert and one personal read");
            brain.Tick(due);
            if (seconds == 0)
            {
                Require(brain.Mode == Screen.Landed, "rotation disabled keeps reset");
                config["ChannelSeconds"] = "10";
                brain.Tick(due);
            }
            Require(brain.Mode == (seconds == 0 ? Screen.NoSignal : Screen.OnAir), "return from reset");
            config["ChannelSeconds"] = "0";
            brain.Tick(due.AddMinutes(5));
            Require(brain.Mode != Screen.Landed, "old reset never reappears");
        }
    }

    private static void OutOfOrderChecks()
    {
        var t = new DateTimeOffset(2026, 12, 14, 1, 0, 0, TimeSpan.Zero);
        var state = new IniFile();
        var notices = new List<Notice>();
        var brain = new Brain(state, null, t.AddMinutes(-1), (type, _) => { notices.Add(type); return true; });
        const string reset = "{\"alert\":{\"kind\":\"reset\",\"id\":\"new\",\"at\":\"2026-12-14T01:00:00Z\"}}";
        const string forecast = "{\"last_reset_at\":\"2026-12-14T01:00:00Z\",\"probabilities\":{\"rounded_24h\":95}}";
        var data = new GlobalState();
        foreach (string time in new[] { "2026-12-14T01:00:01Z", "invalid" })
        foreach (var feed in new[] { ResetFeed.Push, ResetFeed.Forecast })
        {
            var input = (feed == ResetFeed.Push ? reset : forecast).Replace("2026-12-14T01:00:00Z", time);
            try { ResetParser.Apply(data, feed, J.Parse(input), t); }
            catch (FormatException) { continue; }
            throw new InvalidDataException("bad reset time accepted");
        }
        data = ResetParser.Apply(data, ResetFeed.Forecast, J.Parse("{\"probabilities\":{\"rounded_24h\":99}}"), t);
        data = ResetParser.Apply(data, ResetFeed.Push, J.Parse(reset), t);
        brain.Global(ResetFeed.Push, data, t);
        brain.Tick(t);
        brain.Acknowledge();
        brain.Tick(t);
        Require(data.Probability24 == null && brain.Mode == Screen.OnAir, "forget prior forecast");
        var late = ResetParser.Apply(data, ResetFeed.Forecast, J.Parse(forecast.Replace("01:00", "00:00")), t);
        Require(late.Stale(ResetFeed.Forecast, t) && late.Probability24 == null, "forecast behind push");

        var stale = new PersonalState
        {
            FiveHour = new Window { UsedPercent = 100, ResetsAt = t.AddMinutes(5) }, AvailableCount = 3
        };
        Require(!brain.Personal(stale, t.AddSeconds(-1), t) && !brain.Personal(stale, null, t), "late personal data");
        brain.Tick(t);
        Require(state["CreditCount"] == null && notices.Count == 1 && notices[0] == Notice.Landed,
            "stale responses cannot issue alerts or update the credit baseline");
        Require(brain.Personal(new PersonalState { AvailableCount = 1 }, t, t) && state["CreditCount"] == "1",
            "post-reset response accepted");
        brain.Global(ResetFeed.Forecast, ResetParser.Apply(late, ResetFeed.Forecast, J.Parse(forecast), t), t);
        brain.Tick(t);
        Require(notices.Count == 2 && notices[1] == Notice.Forecast, "new forecast cycle");
    }

    private static void RefillChecks()
    {
        var t = DateTimeOffset.FromUnixTimeSeconds(1797220000);
        var file = new IniFile();
        var events = new List<Notice>();
        int reads = 0;
        var brain = new Brain(file, null, t.AddHours(-1), (kind, _) => { events.Add(kind); return true; });
        brain.RequestRead = () => reads++;
        var w = new Window { UsedPercent = 100, ResetsAt = t };
        var limit = new PersonalState { FiveHour = w };
        var after = new PersonalState { FiveHour = new Window { ResetsAt = t.AddHours(5) } };
        void Read(PersonalState value, int seconds)
        {
            var now = t.AddSeconds(seconds);
            brain.Personal(value, now, now);
            brain.Tick(now);
        }
        Read(limit, -601);
        Require(brain.Tick(t.AddMinutes(-10)) == t.AddSeconds(20) && events[0] == Notice.Before, "warning");
        brain.Tick(t.AddSeconds(19));
        Require(reads == 0, "early");
        brain.Tick(t.AddSeconds(20));
        Read(limit, 20);
        brain.Personal(after, null, t.AddSeconds(25));
        Require(reads == 1 && events.Count == 1 && brain.Tick(t.AddSeconds(30)) == t.AddSeconds(50), "not yet");
        brain.Tick(t.AddSeconds(50));
        Read(after, 50);
        Require(reads == 2 && events.Count == 2 && events[1] == Notice.Refill &&
            brain.Mode == Screen.Refill && file["personal:codex:300:1797220000"] != null, "actual drop");
        brain.Tick(t.AddSeconds(650));
        Require(brain.Mode == Screen.OnAir, "refill expiry");

        reads = 0;
        events.Clear();
        brain = new Brain(new IniFile(), null, t.AddHours(-1), (type, _) => { events.Add(type); return true; });
        brain.RequestRead = () => reads++;
        w.UsedPercent = 85;
        Read(limit, -60);
        foreach (int second in new[] { 20, 50, 110, 230, 350, 470, 590 })
        {
            int before = reads;
            brain.Tick(t.AddSeconds(second - 1));
            Require(before == reads, "retry early");
            brain.Tick(t.AddSeconds(second));
            Read(second == 110 ? null : limit, second);
            Require(reads == before + 1, "retry due");
        }
        brain.Tick(t.AddMinutes(10));
        Read(after, 620);
        Require(events.Count == 0 && reads == 7 && brain.ShortUnknown, "unconfirmed");

        var weekly = new PersonalState
        {
            Weekly = new Window { UsedPercent = 70, ResetsAt = t.AddHours(7) },
            AvailableCount = 0
        };
        Read(weekly, 3600);
        weekly.AvailableCount = 1;
        weekly.Credits = new[] { new Credit { Id = "x", Status = "available", ExpiresAt = t.AddHours(26) } };
        Read(weekly, 3601);
        brain.Tick(t.AddHours(2));
        weekly.Weekly.UsedPercent = 100;
        Read(weekly, 21600);
        brain.Tick(t.AddHours(25));
        Require(events.Count == 5 && events[0] == Notice.Spare && events[1] == Notice.Grant &&
            events[2] == Notice.Expire && events[3] == Notice.Before && events[4] == Notice.Expire, "credit");
    }
}
