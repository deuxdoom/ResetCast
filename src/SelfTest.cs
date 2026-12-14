using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using ResetCast.Tv;

namespace ResetCast;

internal static partial class SelfTest
{
    internal static int Run()
    {
        try
        {
            Font();
            Json();
            Fixtures();
            Timing();
            GlobalChecks();
            PersonalChecks();
            AlertChecks();
            RefillChecks();
            foreach (bool landed in new[] { false, true })
            {
                var pcm = Chime.Render(landed);
                Require(pcm.Length == (landed ? 25324 : 11564) && BitConverter.ToInt32(pcm, 40) == pcm.Length - 44
                    && BitConverter.ToInt16(pcm, 44) == 0 && BitConverter.ToInt16(pcm, pcm.Length - 2) == 0,
                    "PCM");
            }
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error is InvalidDataException ? error.Message : error.GetType().Name);
            return 1;
        }
    }

    private static void Timing()
    {
        var timing = new HttpTiming();
        var t = new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);
        TimeSpan Observe(int code, string retry = null) =>
            timing.Observe(code, t, t.AddSeconds(2), t.AddSeconds(11).ToString("r"), retry);

        Require(Observe(429, "75").TotalSeconds == 75 && timing.ClockOffset == TimeSpan.FromSeconds(10),
                "Retry-After seconds");
        Require(Observe(429, t.AddSeconds(101).ToString("r")).TotalSeconds == 90, "Retry-After date");
        Require(Observe(429, "invalid").TotalSeconds == 60, "Retry-After fallback");
        foreach (int wait in new[] { 60, 120, 240, 480, 600, 600 })
            Require(Observe(503).TotalSeconds == wait, "5xx");
        Require(Observe(200) == TimeSpan.Zero && Observe(500).TotalSeconds == 60, "backoff reset");
    }

    private static void Require(bool valid, string test)
    {
        if (!valid) throw new InvalidDataException(test);
    }

    private static void Font()
    {
        // 비대칭 글자로 좌우 비트 순서와 위아래 행 순서를 함께 검사합니다.
        byte[] expected = { 31, 16, 16, 30, 16, 16, 16 };
        byte[] glyph = PixelFont.Get('F');
        Require(glyph.Length == expected.Length, "font");
        for (int row = 0; row < expected.Length; row++)
            Require(glyph[row] == expected[row], "font");
        Require(PixelFont.Get('f') == glyph && PixelFont.Get('~') == PixelFont.Get('?'), "font fallback");
    }

    private static void Json()
    {
        var array = (List<object>)J.Parse(" [false, null, -1.25e+2, \"\\uD83D\\uDCFA\\n\\\"\\\\\\/\"] ");
        Require(array.Count == 4 && array[0] is false && array[1] == null &&
                Equals(array[2], -125d) && Equals(array[3], "📺\n\"\\/"), "JSON");
        Require(J.Get(array, "4") == null && J.Get(array, "0.missing") == null, "JSON path");
        foreach (string bad in new[] { "", "01", "1.", "+1", "1e", "1e9999", "nul", "[1,]", "true false",
                                        "{\"x\":1,\"x\":2}", "{\"x\":}", "\"\\u0g00\"", "\"\\x\"", "\"\n\"",
                                        new string('[', 65) + new string(']', 65) })
        {
            try { J.Parse(bad); }
            catch (FormatException) { continue; }
            throw new InvalidDataException("invalid JSON accepted");
        }
    }

    private static string FixtureDirectory()
    {
        const string relative = @"docs\fixtures";
        if (Directory.Exists(relative)) return Path.GetFullPath(relative);
        for (var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); dir != null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, relative);
            if (Directory.Exists(path)) return path;
        }
        throw new InvalidDataException(relative);
    }

    private static void Fixtures()
    {
        string root = FixtureDirectory();
        void Check(string name, params object[] pairs)
        {
            string path = Path.Combine(root, name + ".json");
            Require(File.Exists(path), name);
            object json;
            try { json = J.Parse(File.ReadAllText(path)); }
            catch (FormatException) { throw new InvalidDataException(name); }
            for (int i = 0; i < pairs.Length; i += 2)
            {
                string key = (string)pairs[i];
                object expected = pairs[i + 1];
                bool ok = Equals(J.Get(json, key), expected);
                if (expected == null)
                {
                    int dot = key.LastIndexOf('.');
                    object parent = dot < 0 ? json : J.Get(json, key.Substring(0, dot));
                    ok &= parent is Dictionary<string, object> map && map.ContainsKey(key.Substring(dot + 1));
                }
                Require(ok, name + " " + key);
            }
        }

        Check("cr_forecast", "probabilities.rounded_24h", 12d, "probabilities.rounded_48h", 23d,
              "official_signal", null, "latest_alert.state", "confirmed", "age_days", 1.9);
        Check("cr_push_latest", "alert.kind", "reset", "alert.event_id", "reset:2131494304573215049",
              "alert.at", "2026-12-12T04:00:02.000Z");
        Check("cr_push_latest_watch.synthetic", "alert.kind", "watch",
              "alert.event_id", "watch:9999999999999999999");
        Check("cr_reset_poll", "open", true, "windows.0.id", "within_24h", "tally.total_votes", 47d);
        Check("cr_status", "degraded", true, "codex", "degraded_performance", "active_incident.impact", "minor");
        Check("cr_timeline_head", "events.0.id", "2131602423676641488", "events.1.announcement_state",
              "announced", "events.5.group", "credits");
        Check("as_rate_limits_weekly_only", "result.rateLimits.primary.windowDurationMins", 10080d,
              "result.rateLimits.primary.usedPercent", 45d, "result.rateLimits.secondary", null);
        Check("as_rate_limits_5h_weekly.synthetic", "result.rateLimits.primary.windowDurationMins", 300d,
              "result.rateLimits.primary.usedPercent", 100d, "result.rateLimits.secondary.windowDurationMins", 10080d,
              "result.rateLimitResetCredits.availableCount", 1d, "result.rateLimitResetCredits.credits.0.status", "available");
        Check("as_rate_limits_updated.synthetic", "method", "account/rateLimits/updated",
              "params.rateLimits.primary.usedPercent", 0d, "params.rateLimits.primary.resetsAt", 1797238000d);

        string html = File.ReadAllText(Path.Combine(root, "otr_hero_snippet.html"));
        string Attribute(string name)
        {
            string marker = " " + name + "=\"";
            int at = html.IndexOf(marker, StringComparison.Ordinal);
            Require(at >= 0, name);
            int start = at + marker.Length;
            int end = html.IndexOf('"', start);
            Require(end > start, name);
            return WebUtility.HtmlDecode(html.Substring(start, end - start));
        }
        Require(Attribute("data-last") == "2026-12-12T04:09:55.719Z" &&
                Attribute("data-last-id") == "2131602423676641488" &&
                Equals(J.Get(J.Parse(Attribute("data-s")), "likely"), "Likely."), "otr_hero_snippet");
    }
}
