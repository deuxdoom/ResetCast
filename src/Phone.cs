#if EXTRAS
using System;
using System.Text;
using System.Threading;

namespace ResetCast;

// 휴대폰에는 공개 신호만 보냅니다. 주소는 ntfy.sh로 고정하고 구독 주제를 로그에 남기지 않습니다.
internal sealed class Phone : IDisposable
{
    private readonly string path;
    private readonly Http http = new Http("https://ntfy.sh/");
    private readonly object gate = new object();
    private string pending;
    private bool running, stopped;

    internal static bool Valid(string topic)
    {
        if (string.IsNullOrEmpty(topic) || topic.Length > 64) return false;
        foreach (char c in topic)
            if (!(c is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_' or '-')) return false;
        return true;
    }

    internal Phone(string topic) => path = "/" + topic;

    internal void Publish(Notice type, string message)
    {
        if (type > Notice.Forecast) return;
        lock (gate)
        {
            if (stopped) return;
            pending = "ResetCast\n" + message + "\n" + Notify.Source;
            if (running) return;
            running = true;
            ThreadPool.QueueUserWorkItem(Send);
        }
    }

    private void Send(object _)
    {
        while (true)
        {
            string text;
            lock (gate)
            {
                if (stopped || pending == null) { running = false; return; }
                text = pending;
                pending = null;
            }
            http.Get(path, message: Encoding.UTF8.GetBytes(text));
        }
    }

    public void Dispose()
    {
        lock (gate) { stopped = true; pending = null; }
        http.Dispose();
    }
}
#endif
