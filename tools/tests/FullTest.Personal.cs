using System;
using System.Diagnostics;
using System.IO;
using ResetCast.Sources;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    // 실제 계정이나 네트워크에 접근하지 않고 같은 테스트 프로그램을 CLI 자리에 실행합니다.
    private static void TestServer()
    {
        if (Console.ReadLine() == null) return;
        using var self = Process.GetCurrentProcess();
        if (self.PriorityClass != ProcessPriorityClass.BelowNormal) return;
        Console.WriteLine("{\"id\":1,\"result\":{}}");
        Console.ReadLine(); // initialized
        Console.ReadLine(); // account/rateLimits/read
        Console.WriteLine("{\"id\":2,\"result\":{\"rateLimits\":{\"primary\":{\"windowDurationMins\":300,\"usedPercent\":30}}}}");
    }

    private static void PersonalChecks()
    {
        using (var server = new AppServer(typeof(FullTest).Assembly.Location))
            Require(server.Read().FiveHour?.UsedPercent == 30, "background CLI priority and response");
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
        foreach (Window w in new[] { weekly.Weekly, both.FiveHour })
        {
            var boundary = w.ResetsAt.Value;
            var check = new RefillCheck();
            check.Observe(w, now, boundary.AddSeconds(-10), null);
            Require(!check.Due(boundary.AddSeconds(4), out var next) && next == boundary.AddSeconds(20) &&
                check.Due(next, out _) && !check.Due(next, out _), "personal boundary");
        }
    }
}
