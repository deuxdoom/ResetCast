using System;
using ResetCast.Tv;
using static ResetCast.SelfTest;
using static ResetCast.Tv.IdleCycle;

namespace ResetCast;

internal static partial class FullTest
{
    private static void IdleChecks()
    {
        var cycle = new IdleCycle(null);
        int pages = Mask(true, true, true, false);
        double delay = 0;
        int Step(long ms, bool hold = false, int home = Elapsed, bool clear = true)
        {
            delay = double.MaxValue;
            int result = cycle.Select(ms, pages, home, hold, ref delay, clear);
            Require(delay > 0, "rotation spin");
            return result;
        }
        Require(cycle.Play && cycle.Seconds == 15 && Step(0) == Elapsed && delay == 6000, "idle defaults");
        Require(Step(6000) == Elapsed && cycle.Act != 0 && delay == 100, "idle starts");
        Require(Step(8600) == Elapsed && cycle.Act == 0 && delay == 6400, "short animation");
        Require(Step(15000) == Forecast && Step(30000) == Remaining && Step(45000) == Elapsed, "TV cycle");
        Require(Step(60000, true) == Elapsed && delay == double.MaxValue, "hold at boundary");
        Require(Step(100000, true) == Elapsed && Step(100100) == Elapsed &&
                Step(115099) == Elapsed && Step(115100) == Forecast, "resume with fresh dwell");
        pages = Mask(true, false, true, false);
        Require(Step(115200) == Elapsed && Step(130200) == Remaining, "skip missing forecast");
        pages |= 1 << Watch;
        Require(Step(145200) == Watch && delay == 15000 && Step(160199) == Watch && cycle.Act == 0 &&
                Step(160200) == Elapsed, "live watch returns in rotation without antics");
        pages = Mask(false, true, false, false);
        Require(Step(170000) == Forecast && Step(180000) == Forecast, "forecast only");
        pages = 0;
        Require(Step(180001) == 0 && cycle.Act == 0 && delay == double.MaxValue, "no channels");
        cycle.Play = false;
        pages = Mask(true, true, true, true);
        Require(Step(200000, home: 4) == 4 && Step(215000) == Elapsed && Step(230000) == Forecast &&
                Step(245000) == Remaining && Step(260000) == 4 && cycle.Act == 0, "pet slot");
        cycle.Seconds = 0;
        Require(Step(300000) == Elapsed && delay == double.MaxValue, "rotation off");
        cycle = new IdleCycle(null);
        pages = Mask(false, false, false, false, true);
        Require(Step(100) == Clock, "initial clock while waiting for limits");
        pages |= 1 << Elapsed;
        Require(Step(1800) == Clock && delay == 3300 && Step(5099) == Clock && Step(5100) == Elapsed,
            "first clock lasts five seconds including initial read");
        Require(Step(20100) == Clock && delay == 15000, "regular clock keeps user interval");
        cycle.Reset();
        pages = 1 << Clock;
        Require(Step(0) == Clock && Step(12000) == Clock, "keep clock if there is no next channel");
        pages |= 1 << Forecast;
        Require(Step(12001, true) == Clock && Step(12200) == Forecast, "late data and hover");
        pages = Mask(true, true, true, true);
        cycle = new IdleCycle(new IniFile { ["ChannelSeconds"] = "10", ["IdlePlay"] = "false" });
        Require(Step(0) == Elapsed && delay == 10000 && Step(10000) == Forecast, "config");
        Require(Step(999999) == Remaining && delay == 10000, "no burst after sleep");
        cycle = new IdleCycle(new IniFile { ["ChannelSeconds"] = "1" });
        Require(cycle.Seconds == 15, "invalid interval");
        Step(0);
        Step(6000);
        Require(cycle.Act != 0, "clock started");
        Step(6100, clear: false);
        Require(cycle.Act == 0 && delay == 8900, "errors stop antics");
        cycle.Reset();
        pages = Mask(true, true, true, false);
        Require(Step(6200, home: Forecast) == Forecast, "priority reset");
        int last = 0, count = 0;
        long at = 6200;
        while (at < 3600000)
        {
            Require(delay >= 1 && delay <= 15000, "bounded wake interval");
            at += (long)delay;
            Step(at);
            if (cycle.Act == 0 || cycle.Age != 0) continue;
            Require(cycle.Act != last && at - cycle.Since >= 3000, "readable and varied");
            last = cycle.Act;
            count++;
        }
        Require(count >= 40 && count <= 100, "bounded play schedule");

        using var tv = new Renderer(1);
        var a = new Frame { Head = "LOADING...", Mode = Screen.OnAir, Big = "32%", Fraction = .32 };
        var b = new Frame { Head = "FORECAST 24H", Mode = Screen.Forecast, Big = "49%", Fraction = .49 };
        tv.Draw(a);
        var body = tv.Image.GetPixel(12, 65);
        var bar = tv.Image.GetPixel(44, 102);
        for (int i = 0; i <= 10; i++)
        {
            tv.Draw(b, from: a, turn: i / 10d);
            Require(tv.Image.GetPixel(12, 65) == body, "fixed cabinet");
        }
        for (a.Act = 1; a.Act <= 4; a.Act++)
            for (a.Age = 0; a.Age < ActMs; a.Age += 100)
            {
                tv.Draw(a);
                Require(tv.Image.GetPixel(44, 102) == bar && tv.Image.GetPixel(12, 65) == body, "live bar");
            }
    }
}
