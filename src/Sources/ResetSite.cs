using System;
using System.Diagnostics;
using System.Threading;

namespace ResetCast.Sources;

internal sealed class ResetSite : IDisposable
{
    private static readonly string[] Paths = { "/api/push/latest", "/api/forecast", "/api/status" };
    private readonly Http http = new Http("https://codex-reset.com/");
    private readonly Http secondary = new Http("https://opentherank.com/");
    private TimeSpan fallbackAt = TimeSpan.FromMinutes(30);
    internal volatile string Announcement;
    private readonly ResetSchedule schedule = new ResetSchedule();
    private readonly Stopwatch clock = new Stopwatch();
    private readonly Settings settings;
    private readonly object gate = new object();
    private volatile bool stopped;
    private int pending;
    private volatile GlobalState current = new GlobalState();

    internal GlobalState Current => current;
    internal int StatusCode => http.StatusCode;
    internal DateTimeOffset Now => DateTimeOffset.UtcNow + (http.ClockOffset ?? TimeSpan.Zero);
    // 작업 스레드에서 전달합니다. 실패하면 이전 Current는 유지하고 null을 보냅니다.
    internal event Action<ResetFeed, GlobalState> Updated;

    internal ResetSite(Settings settings) => this.settings = settings;

    internal void Start()
    {
        lock (gate)
        {
            if (stopped || clock.IsRunning) return;
            clock.Start();
            new Thread(Run) { IsBackground = true, Name = "ResetCast", Priority = ThreadPriority.BelowNormal }.Start();
        }
    }

    private TimeSpan Delay(out ResetFeed feed)
    {
        if (pending != 0)
        {
            feed = (pending & 1) != 0 ? ResetFeed.Push :
                   (pending & 2) != 0 ? ResetFeed.Forecast : ResetFeed.Status;
            var waitForSite = http.RetryAfter;
            if (waitForSite == TimeSpan.Zero) pending &= ~(1 << (int)feed);
            return waitForSite;
        }
        var wait = schedule.Next(clock.Elapsed, current.Hot(Now), out feed);
        var retry = http.RetryAfter;
        return wait > retry ? wait : retry;
    }

    internal void Resume(bool all = false, bool clockChanged = false)
    {
        lock (gate)
        {
            if (clockChanged) http.ClockChanged();
            pending |= all ? 7 : 1;
            Monitor.Pulse(gate);
        }
    }

    // 긴 유휴 간격마다 스레드 풀 작업자를 새로 만들지 않고 다음 기한까지 잠듭니다.
    private void Run()
    {
        while (!stopped)
        {
            ResetFeed feed;
            bool alternate;
            lock (gate)
            {
                if (stopped) return;
                var wait = Delay(out feed);
                var fallback = fallbackAt - clock.Elapsed;
                alternate = fallback < wait;
                if (alternate) wait = fallback;
                if (wait > TimeSpan.Zero)
                {
                    int ms = (int)Math.Min(int.MaxValue, Math.Ceiling(wait.TotalMilliseconds));
                    Monitor.Wait(gate, ms);
                    continue;
                }
            }
            if (!alternate) Poll(feed);
            else
            {
                var html = secondary.Get("/codex-reset/");
                Announcement = Fallbacks.Announcement(html, Now);
                fallbackAt = clock.Elapsed + TimeSpan.FromMinutes(15);
                if (!stopped) Updated?.Invoke(ResetFeed.Report, current);
            }
        }
    }

    private void Poll(ResetFeed feed)
    {
        var start = clock.Elapsed;
        string id = current.AlertId;
        string body = http.Get(Paths[(int)feed]);
        if (stopped) return;
        GlobalState update = null;
        if (body == null)
            settings?.Log.Write(StatusCode == 0 ? LogEvent.NetworkError : LogEvent.HttpError, StatusCode);
        else
        {
            try
            {
                var json = J.Parse(body);
                update = ResetParser.Apply(current, feed, json, Now, http.PublishedCheckedAt);
                current = update;
                if (feed != ResetFeed.Status && !update.Stale(feed, Now))
                {
                    fallbackAt = clock.Elapsed + TimeSpan.FromMinutes(30);
                    Announcement = null;
                }
                settings?.Log.CaptureWatch(settings.State, feed, json, body);
            }
            catch (FormatException) { settings?.Log.Write(LogEvent.InvalidResponse); }
        }
        schedule.Sent(feed, start, id != current.AlertId);
        Updated?.Invoke(feed, update);
    }

    public void Dispose()
    {
        lock (gate)
        {
            stopped = true;
            Monitor.Pulse(gate);
            Updated = null;
        }
        http.Dispose();
        secondary.Dispose();
    }
}
