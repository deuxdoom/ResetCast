using System;

namespace ResetCast.Sources;

// 경로별 기한은 단조 시계로 계산합니다. 세 경로가 한 사이트의 요청 한도를 공유합니다.
internal sealed class ResetSchedule
{
    private readonly Random random = new Random();
    private TimeSpan lastPush, forecast, status, allowed;
    private double jitter;
    private bool urgent;

    internal TimeSpan Next(TimeSpan elapsed, bool hot, out ResetFeed feed)
    {
        double seconds = elapsed.TotalMinutes < 10 || hot ? 60 : 120;
        TimeSpan due = jitter == 0 ? TimeSpan.Zero :
            lastPush + TimeSpan.FromSeconds(Math.Max(60, seconds * jitter));
        feed = ResetFeed.Push;
        if (forecast < due || urgent)
        {
            due = forecast;
            feed = ResetFeed.Forecast;
        }
        if (status < due && !urgent)
        {
            due = status;
            feed = ResetFeed.Status;
        }
        if (due < allowed) due = allowed;
        return due > elapsed ? due - elapsed : TimeSpan.Zero;
    }

    internal void Sent(ResetFeed feed, TimeSpan elapsed, bool alertChanged)
    {
        allowed = elapsed + TimeSpan.FromMinutes(1);
        switch (feed)
        {
            case ResetFeed.Push:
                lastPush = elapsed;
                jitter = 0.9 + 0.2 * random.NextDouble();
                if (alertChanged)
                {
                    urgent = true;
                    forecast = elapsed;
                }
                break;
            case ResetFeed.Forecast:
                forecast = elapsed + TimeSpan.FromMinutes(15);
                urgent = false;
                break;
            case ResetFeed.Status:
                status = elapsed + TimeSpan.FromMinutes(10);
                break;
        }
    }
}
