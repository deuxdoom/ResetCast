using System;
using System.Diagnostics;
using System.Threading;

namespace ResetCast.Sources;

internal sealed class ResetSite : IDisposable
{
    private static readonly string[] Paths = { "/api/push/latest", "/api/forecast", "/api/status" };
    private readonly Http http = new Http("https://codex-reset.com/");
    private readonly ResetSchedule schedule = new ResetSchedule();
    private readonly Stopwatch clock = new Stopwatch();
    private readonly Settings settings;
    private readonly Timer timer;
    private readonly object gate = new object();
    private bool stopped;
    private volatile GlobalState current = new GlobalState();

    internal GlobalState Current => current;
    internal int StatusCode => http.StatusCode;
    internal DateTimeOffset Now => DateTimeOffset.UtcNow + (http.ClockOffset ?? TimeSpan.Zero);
    // 작업 스레드에서 전달합니다. 실패하면 이전 Current는 유지하고 null을 보냅니다.
    internal event Action<ResetFeed, GlobalState> Updated;

    internal ResetSite(Settings settings)
    {
        this.settings = settings;
        timer = new Timer(Tick, null, Timeout.Infinite, Timeout.Infinite);
    }

    internal void Start()
    {
        lock (gate)
        {
            if (stopped || clock.IsRunning) return;
            clock.Start();
            timer.Change(0, Timeout.Infinite);
        }
    }

    private TimeSpan Delay(out ResetFeed feed)
    {
        var wait = schedule.Next(clock.Elapsed, current.Hot(Now), out feed);
        var retry = http.RetryAfter;
        return wait > retry ? wait : retry;
    }

    private void Tick(object unused)
    {
        lock (gate) if (stopped) return;
        if (Delay(out var feed) == TimeSpan.Zero)
        {
            var start = clock.Elapsed;
            string id = current.AlertId;
            string body = http.Get(Paths[(int)feed]);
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
                    settings?.Log.CaptureWatch(settings.State, feed, json, body);
                }
                catch (FormatException) { settings?.Log.Write(LogEvent.InvalidResponse); }
            }
            schedule.Sent(feed, start, id != current.AlertId);
            Updated?.Invoke(feed, update);
        }
        // 완료 후에만 다음 작업을 예약해 느린 네트워크에서도 요청이 겹치지 않습니다.
        lock (gate)
        {
            if (stopped) return;
            double ms = Math.Ceiling(Delay(out _).TotalMilliseconds);
            timer.Change((int)Math.Min(int.MaxValue, ms), Timeout.Infinite);
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            stopped = true;
            timer.Dispose();
            Updated = null;
        }
    }
}
