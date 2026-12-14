using System;

namespace ResetCast;

// 다음 창의 리셋 시각이 먼저 보고돼도 원래 창의 사용률과 기한을 보존합니다.
internal sealed class RefillCheck
{
    private DateTimeOffset reset, check;
    private int used, delay;
    private bool waiting;
    internal bool Unknown { get; private set; }
    internal bool Pending(DateTimeOffset now) => reset != default && now >= reset;

    internal bool Due(DateTimeOffset now, out DateTimeOffset next)
    {
        next = default;
        if (reset == default) return false;
        var end = reset.AddMinutes(10);
        if (now >= end)
        {
            Unknown = used > 0;
            reset = default;
            return false;
        }
        if (!waiting && now >= check)
        {
            waiting = true;
            next = end;
            return true;
        }
        next = waiting || check > end ? end : check;
        return false;
    }

    internal void Observe(Window window, DateTimeOffset? requested, DateTimeOffset now,
                          Func<DateTimeOffset, bool> confirmed)
    {
        if (reset != default && now >= reset)
        {
            if (now >= reset.AddMinutes(10)) Unknown = used > 0;
            else
            {
                // 구독 갱신이나 예정 시각 전에 시작한 요청은 재조회로 세지 않습니다.
                if (!(requested >= reset.AddSeconds(20))) return;
                if (used > 0 && !(window != null && window.UsedPercent < used && confirmed(reset)))
                {
                    if (requested >= check)
                    {
                        waiting = false;
                        check = now.AddSeconds(delay);
                        delay = Math.Min(120, delay * 2);
                    }
                    return;
                }
                Unknown = false;
            }
            reset = default;
        }
        if (window == null) return;
        if (window.ResetsAt is DateTimeOffset at && at < DateTimeOffset.MaxValue.AddMinutes(-10) &&
            at.AddSeconds(20) > now)
        {
            reset = at;
            used = window.UsedPercent;
            check = at.AddSeconds(20);
            delay = 30;
            waiting = false;
        }
        else reset = default;
    }
}
