using System;

namespace ResetCast;

internal sealed partial class Brain
{
    private readonly RefillCheck shortLimit = new RefillCheck(), weekly = new RefillCheck();
    private PersonalState personal;
    private DateTimeOffset? readAfter;
    internal bool ShortUnknown => shortLimit.Unknown;
    internal bool WeekUnknown => weekly.Unknown;
    internal bool RefilledWeek { get; private set; }
    internal bool Checking(bool week, DateTimeOffset now) => (week ? weekly : shortLimit).Pending(now);

    internal bool Personal(PersonalState data, DateTimeOffset? requested, DateTimeOffset now)
    {
        if (readAfter != null && !(requested >= readAfter)) return false;
        readAfter = null;
        shortLimit.Observe(data?.FiveHour, requested, now, time => Refilled(false, time, now));
        weekly.Observe(data?.Weekly, requested, now, time => Refilled(true, time, now));
        personal = data;
        if (data?.AvailableCount is int count && requested != null) Grants(count, data.Credits, now);
        return true;
    }

    private bool Refilled(bool week, DateTimeOffset time, DateTimeOffset now)
    {
        string key = "personal:codex:" + (week ? "10080:" : "300:") + Stamp(time);
        if (state[key] != null) return true;
        if (!Send(key, Notice.Refill, Voice.Refill(week))) return false;
        RefilledWeek = week;
        refillUntil = now.AddMinutes(10);
        return true;
    }

    private void PersonalTimers(DateTimeOffset now)
    {
        void Check(RefillCheck limit)
        {
            if (limit.Due(now, out var due)) refresh = true;
            At(due, now);
        }
        Check(shortLimit);
        Check(weekly);

        void Before(Window w, bool week)
        {
            if (!(w?.ResetsAt > now)) return;
            var reset = w.ResetsAt.Value;
            int left = 100 - w.UsedPercent;
            bool spare = week && left >= 30;
            if (!spare && left != 0) return;
            int mins = spare ? 360 : week ? 60 : 10;
            if ((reset - now).TotalMinutes > mins) At(reset.AddMinutes(-mins), now);
            else
            {
                string key = (spare ? "spare:" : "before:") + (week ? "10080:" : "300:") + Stamp(reset);
                Send(key, spare ? Notice.Spare : Notice.Before, Voice.Before(week, reset - now, left));
            }
        }
        Before(personal?.FiveHour, false);
        Before(personal?.Weekly, true);

        if (!(personal?.AvailableCount > 0) || personal.Credits == null) return;
        foreach (var c in personal.Credits)
        {
            if (c.Status != "available" || !(c.ExpiresAt > now) || string.IsNullOrEmpty(c.Id)) continue;
            var expire = c.ExpiresAt.Value;
            var left = expire - now;
            if (left.TotalHours > 24) At(expire.AddHours(-24), now);
            else
            {
                if (left.TotalHours > 1) At(expire.AddHours(-1), now);
                string key = "credit:" + Key(c.Id) + (left.TotalHours > 1 ? ":24h" : ":1h");
                Send(key, Notice.Expire, Voice.Expire(expire, now));
            }
        }
    }

    private void Grants(int count, Credit[] credits, DateTimeOffset now)
    {
        bool known = int.TryParse(state["CreditCount"], out int previous);
        long.TryParse(state["CreditSince"], out long since);
        int added = 0;
        long latest = since;
        if (known && count > 0 && credits != null)
            foreach (var c in credits)
                if (c.Status == "available" && !(c.ExpiresAt <= now) && c.GrantedAt <= now &&
                    c.GrantedAt?.ToUnixTimeSeconds() > since)
                {
                    latest = Math.Max(latest, c.GrantedAt.Value.ToUnixTimeSeconds());
                    added++;
                }
        if (known && (count > previous || added > 0))
        {
            int n = Math.Min(count, Math.Max(count - previous, added));
            string key = "grant:" + since + ":" + count;
            if (state[key] == null && !Send(key, Notice.Grant, Voice.Grant(n))) return;
        }
        state["CreditCount"] = count.ToString();
        // 변화가 없는 정기 조회에서는 상태 파일을 다시 쓰지 않습니다.
        if (!known || count != previous) state["CreditSince"] = Stamp(now);
        else if (latest > since) state["CreditSince"] = latest.ToString();
    }
}
