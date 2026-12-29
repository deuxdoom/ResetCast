using System;
using ResetCast.Sources;

namespace ResetCast.Tv;

internal sealed partial class TvWindow
{
    private readonly IdleCycle cycle;
    private bool menuOpen, petTurn;
    private int channel;
    private long turn = -IdleCycle.TurnMs;
    private Frame outgoing;

    private int SelectChannel(DateTimeOffset now, long ms, ref double delay)
    {
        // 새 예고만 먼저 보여 주고, 유효한 동안에는 일반 순환에 포함합니다.
        bool watch = brain.Mode == Screen.Watch;
        if (watch && cycle.Seconds == 0) { cycle.Reset(); return page; }
        bool normal = watch || brain.Mode is Screen.OnAir or Screen.Forecast;
        if (clockMode == "fixed" && page == 0 && !ShowingNotice && (normal || brain.Mode == Screen.NoSignal))
        {
            cycle.Reset();
            return IdleCycle.Clock;
        }
        if (page != 0 || !normal || ShowingNotice || brain.ShortUnknown || brain.WeekUnknown)
        {
            cycle.Reset();
            return watch && page == 0 && !ShowingNotice ? IdleCycle.Elapsed : page;
        }
        var w = current?.FiveHour ?? current?.Weekly;
        var data = brain.GlobalData;
        bool personal = status == PersonalStatus.Ready && w != null;
        bool forecast = data.ForecastUntil > now && data.Probability24 != null && errors[1] == null;
        bool clear = !data.ServiceBadge(now) && status != PersonalStatus.Failed &&
                     errors[0] == null && errors[1] == null && errors[2] == null;
        bool pet = petMode && clear;
        int mask = IdleCycle.Mask(personal && w.ResetsAt > now, forecast, personal, pet,
                                  clockMode == "rotate" && clear && cycle.Seconds > 0,
                                  watch);
        int home = brain.Mode == Screen.Forecast ? IdleCycle.Forecast : pet ? IdleCycle.Pet : IdleCycle.Elapsed;
        // 한도나 예보를 아직 받지 못해도 예고가 유일한 채널로 고정되지 않게 합니다.
        if (mask == 1 << IdleCycle.Watch) mask |= 1 << IdleCycle.Elapsed;
        return cycle.Select(ms, mask, home, Holding, ref delay, clear);
    }

    private void PaintChannel(DateTimeOffset now, long ms, ref double delay)
    {
        int previous = channel;
        channel = SelectChannel(now, ms, ref delay);
        bool switched = channel != previous;
        if (switched)
        {
            turn = -IdleCycle.TurnMs;
            petTurn = channel == IdleCycle.Pet || previous == IdleCycle.Pet;
            if (channel > 0 && previous > 0 && frame.Badge == null && !ShowingNotice &&
                (!petTurn || petMode))
            {
                outgoing = frame;
                turn = ms;
            }
            dots = ms;
        }
        frame = Compose(now, ms, channel, ref delay);
        if (frame.Badge != null || ShowingNotice || channel == 0) turn = -IdleCycle.TurnMs;
        double progress = Math.Min(1, (ms - turn) / (double)IdleCycle.TurnMs);
        showingPet = channel == IdleCycle.Pet;
        if (showingPet && switched) petAt = ms + (progress < 1 ? IdleCycle.TurnMs : 0);
        if (petTurn && progress < 1)
        {
            double p = showingPet ? progress : 1 - progress;
            float reveal = (float)(p * p * (3 - 2 * p));
            Frame info = showingPet ? outgoing : frame;
            Frame pet = showingPet ? frame : outgoing;
            renderer.DrawPet(reveal < Pet.FaceAt ? info : pet, 0, 0, reveal: reveal);
            delay = Math.Min(delay, 33);
            return;
        }
        if (showingPet)
        {
            PetFrame(ms, ref delay);
            return;
        }
        double boot = Math.Min(1, ms / 400.0);
        double burst = frame.Mode == Screen.Landed ? Math.Min(1, (ms - celebration) / 1200.0) : 1;
        if (frame.Badge == null && cycle.Act != 0)
        {
            frame.Act = cycle.Act;
            frame.Age = cycle.Age;
        }
        renderer.Draw(frame, boot, burst, outgoing, progress);

        if (boot < 1 || burst < 1 || progress < 1) delay = Math.Min(delay, 33);
        if (frame.Mode == Screen.Watch) delay = Math.Min(delay, 500 - ms % 500);
        if (ms - dots < 3000 && frame.Head.StartsWith("LOADING", StringComparison.Ordinal))
            delay = Math.Min(delay, 1000 - (ms - dots) % 1000);
        if (Public(frame.Mode)) delay = Math.Min(delay, 5000 - ms % 5000);
    }
}
