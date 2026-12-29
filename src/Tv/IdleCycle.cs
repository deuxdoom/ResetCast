using System;

namespace ResetCast.Tv;

// UI의 단조 시각만 사용합니다. 데이터 조회나 알림 시각에는 관여하지 않습니다.
internal sealed class IdleCycle
{
    internal const int Elapsed = 1, Forecast = 2, Remaining = 3, Pet = 4, Clock = 5, Watch = 6;
    internal const int TurnMs = 330, ActMs = 2600;
    internal const int ClockPreviewMs = 5000;
    internal int Seconds;
    internal bool Play;
    internal int Channel { get; private set; }
    internal long Since { get; private set; }
    internal int Act { get; private set; }
    internal int Age { get; private set; }

    private readonly Random random = new Random();
    private long turnAt, playAt, started;
    private int lastAct;
    private bool firstClock;

    internal IdleCycle(IniFile config)
    {
        Seconds = Settings.ChannelSeconds(config);
        Play = config?.Enabled("IdlePlay") ?? true;
    }

    internal void Reset()
    {
        Channel = Act = 0;
        turnAt = playAt = 0;
    }

    internal static int Mask(bool time, bool forecast, bool left, bool pet, bool clock = false, bool watch = false) =>
        (time ? 1 << Elapsed : 0) | (forecast ? 1 << Forecast : 0) |
        (left ? 1 << Remaining : 0) | (pet ? 1 << Pet : 0) | (clock ? 1 << Clock : 0) |
        (watch ? 1 << Watch : 0);

    private static int Next(int page, int mask)
    {
        for (int i = 0; i < Watch; i++)
        {
            page = page % Watch + 1;
            if ((mask & (1 << page)) != 0) return page;
        }
        return 0;
    }

    internal int Select(long ms, int mask, int home, bool paused, ref double delay, bool allowAct = true)
    {
        if (mask == 0) { Reset(); return 0; }
        int next = Channel;
        bool rotate = Seconds > 0 && (mask & (mask-1)) != 0;
        // 첫 데이터가 늦게 도착해도 시계를 처음 표시한 시각부터 계산합니다.
        if (Channel == Clock && firstClock) turnAt = Since + ClockPreviewMs;
        if (Seconds == 0 && (mask & (1 << home)) == 0) { Reset(); return 0; }
        if (Seconds == 0 || (mask & (1 << Channel)) == 0)
            next = (mask & (1 << home)) != 0 ? home : Next(0, mask);
        else if (rotate && !paused && turnAt > 0 && ms >= turnAt)
            next = Next(Channel, mask);

        if (next != Channel)
        {
            firstClock = next == Clock && Channel == 0;
            Channel = next;
            Since = ms;
            turnAt = Act = 0;
            if (Channel == Pet) playAt = ms + 6000;
        }
        if (paused)
        {
            turnAt = playAt = Act = 0;
            return Channel;
        }

        if (rotate)
        {
            if (turnAt == 0) turnAt = ms + Seconds * 1000L;
            delay = Math.Min(delay, turnAt - ms);
        }
        else turnAt = 0;

        // 처음 보는 숫자는 충분히 읽게 하고, 채널 경계에 걸치는 동작은 다음 화면으로 미룹니다.
        if (!Play || !allowAct) { playAt = Act = 0; return Channel; }
        if (Channel is Clock or Watch) { Act = 0; return Channel; }
        if (playAt == 0) playAt = ms + (lastAct == 0 ? 6000 : random.Next(38000, 66001));
        if (Act != 0)
        {
            Age = (int)Math.Min(ActMs, ms - started);
            if (Age >= ActMs) Act = 0;
        }
        if (Act == 0 && ms >= playAt)
        {
            if (ms - Since < 3000) playAt = Since + 3000;
            else if (turnAt > 0 && turnAt - ms < ActMs + 700) playAt = turnAt + 3000;
            else
            {
                Act = lastAct == 0 ? random.Next(1, 5) : (lastAct - 1 + random.Next(1, 4)) % 4 + 1;
                lastAct = Act;
                started = ms;
                Age = 0;
                playAt = ms + random.Next(38000, 66001);
            }
        }
        delay = Math.Min(delay, Act != 0 ? 100 - Age % 100 : playAt - ms);
        return Channel;
    }
}
