using System;
using System.IO;
using ResetCast.Sources;

namespace ResetCast;

internal static partial class SelfTest
{
    private static void PersonalChecks()
    {
        object Load(string name) => J.Parse(File.ReadAllText(
            Path.Combine(FixtureDirectory(), "as_rate_limits_" + name + ".json")));
        var now = DateTimeOffset.FromUnixTimeSeconds(1797210000);
        var weekly = RateLimits.Read(J.Get(Load("weekly_only"), "result"));
        Require(weekly.FiveHour == null && weekly.Weekly?.UsedPercent == 45 &&
                weekly.Weekly.Remaining(now)?.TotalSeconds == 442800, "weekly only");
        Require(weekly.AvailableCount == 0 && weekly.Credits?.Length == 0, "empty credits");

        var both = RateLimits.Read(J.Get(Load("5h_weekly.synthetic"), "result"));
        Require(both.FiveHour?.UsedPercent == 100 && both.Weekly?.UsedPercent == 62 &&
                both.FiveHour.Remaining(now)?.TotalSeconds == 10000 &&
                both.Weekly.Remaining(now)?.TotalSeconds == 490000, "two windows");
        Require(both.AvailableCount == 1 && both.Credits?.Length == 1 &&
                both.Credits[0].ExpiresAt?.ToUnixTimeSeconds() == 1797600000, "credit expiry");
        Require(both.FiveHour.Remaining(now.AddDays(1)) == TimeSpan.Zero &&
                both.FiveHour.UsedPercent == 100, "time alone");
        var changed = RateLimits.Update(J.Get(Load("updated.synthetic"), "params.rateLimits"), both);
        Require(changed.FiveHour?.UsedPercent == 0 && changed.AvailableCount == 1 &&
                changed.OrdinaryUsageAllowed == null, "limits updated");

        var partial = RateLimits.Read(J.Parse("{\"rateLimits\":{\"primary\":{\"windowDurationMins\":60}," +
            "\"secondary\":{\"windowDurationMins\":300,\"usedPercent\":80}}," +
            "\"rateLimitResetCredits\":{\"availableCount\":2,\"credits\":null}}"));
        Require(partial.Weekly == null && partial.FiveHour?.UsedPercent == 80 &&
                partial.FiveHour.Remaining(now) == null && partial.AvailableCount == 2 &&
                partial.Credits == null, "unknown window and omitted details");
        Require(PersonalSource.Next(weekly, now) == now.AddMinutes(15) &&
                PersonalSource.Next(partial, now) == now.AddMinutes(5), "personal cadence");
        var boundary = weekly.Weekly.ResetsAt.Value;
        Require(PersonalSource.Next(weekly, boundary.AddSeconds(-10)) == boundary.AddSeconds(20) &&
                PersonalSource.Next(weekly, boundary.AddSeconds(20)) == boundary.AddMinutes(15).AddSeconds(20),
                "weekly boundary");
        var shortReset = both.FiveHour.ResetsAt.Value;
        Require(PersonalSource.Next(both, shortReset.AddSeconds(4)) == shortReset.AddSeconds(20),
                "5h boundary");
    }
}
