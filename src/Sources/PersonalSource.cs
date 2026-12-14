using System;
using System.ComponentModel;
using System.IO;
using System.Threading;

namespace ResetCast.Sources;

internal enum PersonalStatus { Loading, Ready, NeedCli, Failed }

internal sealed class PersonalSource : IDisposable
{
    private readonly object gate = new object();
    private readonly Settings settings;
    private readonly bool keepAlive;
    private readonly Wham fallback;
    private readonly Func<DateTimeOffset> clock;
    private bool running, refresh;
    private volatile bool stopped;
    private AppServer server;
    private object notification;

    internal PersonalState Current { get; private set; }
    internal PersonalStatus Status { get; private set; }
    internal event Action<PersonalStatus, PersonalState, DateTimeOffset?> Updated;

    internal PersonalSource(Settings settings, Func<DateTimeOffset> clock)
    {
        this.settings = settings;
        this.clock = clock;
        if (string.Equals(settings?.Config["WhamFallback"], "true", StringComparison.OrdinalIgnoreCase))
            fallback = new Wham();
        string option = settings?.Config["CodexKeepAlive"];
        keepAlive = option == "1" || string.Equals(option, "true", StringComparison.OrdinalIgnoreCase);
    }

    internal void Start()
    {
        lock (gate)
        {
            if (running || stopped) return;
            running = true;
            new Thread(Run) { IsBackground = true, Name = "ResetCast Codex", Priority = ThreadPriority.BelowNormal }.Start();
        }
    }

    internal void Refresh()
    {
        lock (gate)
        {
            refresh = true;
            Monitor.Pulse(gate);
        }
    }

    internal static DateTimeOffset Next(PersonalState state, DateTimeOffset lastRead)
    {
        bool busy = state?.FiveHour?.UsedPercent >= 80 || state?.Weekly?.UsedPercent >= 80;
        // 경계 재확인과 재시도는 RefillCheck에서만 예약합니다.
        return lastRead.AddMinutes(busy ? 5 : 15);
    }

    private void Run()
    {
        // 첫 화면과 HTTPS 초기화가 끝날 여유를 둡니다. 직접 새로고침과 확정 재조회는 바로 시작합니다.
        lock (gate)
        {
            if (!refresh && !stopped) Monitor.Wait(gate, 1200);
            refresh = true;
        }
        var lastRead = DateTimeOffset.UtcNow;
        while (!stopped)
        {
            object limits;
            lock (gate)
            {
                if (stopped) return;
                var now = DateTimeOffset.UtcNow;
                var delay = Next(Current, lastRead) - now;
                if (!refresh && notification == null && delay > TimeSpan.Zero)
                {
                    Monitor.Wait(gate, (int)Math.Ceiling(Math.Min(delay.TotalMilliseconds, 900000)));
                    continue;
                }
                // 갱신 알림이 연속으로 와도 정기 조회와 크레딧 재확인은 미루지 않습니다.
                limits = refresh || delay <= TimeSpan.Zero ? null : notification;
                notification = null;
                refresh = false;
                if (limits == null) lastRead = now;
            }
            DateTimeOffset? requested = null;
            if (limits == null)
            {
                requested = clock();
                Read();
                if (!stopped && Status != PersonalStatus.Ready && fallback?.Read() is PersonalState recovered)
                {
                    Current = recovered;
                    Status = PersonalStatus.Ready;
                }
            }
            else
            {
                try { Current = RateLimits.Update(limits, Current); }
                catch (FormatException) { continue; }
                Status = PersonalStatus.Ready;
            }
            if (!stopped) Updated?.Invoke(Status, Current, requested);
        }
    }

    private void Read()
    {
        try
        {
            var client = server;
            if (client == null || client.Closed)
            {
                Release();
                string path = CodexCli.Find(settings?.Config["CodexPath"]);
                if (path == null)
                {
                    Status = PersonalStatus.NeedCli;
                    return;
                }
                lock (gate)
                {
                    if (stopped) return;
                    client = new AppServer(path, keepAlive ? value => Notify(client, value) : null);
                    server = client;
                }
            }
            Current = client.Read();
            Status = PersonalStatus.Ready;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or Win32Exception
                                   or TimeoutException or FormatException or ArgumentException
                                   or UnauthorizedAccessException or InvalidOperationException)
        {
            Status = PersonalStatus.Failed;
            if (!stopped) settings?.Log.Write(LogEvent.CodexError);
        }
        finally
        {
            if (!keepAlive || Status != PersonalStatus.Ready) Release();
        }
    }

    private void Notify(AppServer client, object limits)
    {
        lock (gate)
        {
            if (client != server || stopped || limits == null) return;
            notification = limits;
            Monitor.Pulse(gate);
        }
    }

    private void Release()
    {
        AppServer client;
        lock (gate)
        {
            client = server;
            server = null;
            notification = null;
        }
        client?.Dispose();
    }

    public void Dispose()
    {
        fallback?.Dispose();
        lock (gate)
        {
            stopped = true;
            Updated = null;
            Monitor.Pulse(gate);
        }
        Release();
    }
}
