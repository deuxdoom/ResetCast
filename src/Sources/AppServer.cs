using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32.SafeHandles;

namespace ResetCast.Sources;

// 한 작업자만 요청을 보내고, 표준 출력은 연결이 살아 있는 동안 계속 비웁니다.
internal sealed class AppServer : IDisposable
{
    private const int TimeoutMs = 15000;
    private readonly object gate = new object();
    private readonly Process child;
    private readonly Action<object> updated;
    private SafeFileHandle job;
    private int id;
    private bool replied, closed, disposed;
    private object result;

    internal AppServer(string path, Action<object> updated = null)
    {
        child = new Process { StartInfo = CodexCli.Command(path) };
        this.updated = updated;
    }

    internal bool Closed { get { lock (gate) return closed; } }

    internal PersonalState Read()
    {
        var clock = Stopwatch.StartNew();
        try
        {
            lock (gate)
            {
                if (closed) throw new EndOfStreamException();
                if (job == null)
                {
                    job = ChildJob.Start(child);
                    _ = Drain(child.StandardError);
                    _ = Receive(child.StandardOutput);
                    string version = typeof(AppServer).Assembly.GetName().Version.ToString(3);
                    Request(clock, "initialize", "{\"clientInfo\":{\"name\":\"resetcast\",\"version\":\""
                            + version + "\"}}");
                    Send("{\"jsonrpc\":\"2.0\",\"method\":\"initialized\"}");
                }
                return RateLimits.Read(Request(clock, "account/rateLimits/read"));
            }
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    private void Send(string json)
    {
        byte[] data = Encoding.UTF8.GetBytes(json + "\n");
        var stream = child.StandardInput.BaseStream;
        stream.Write(data, 0, data.Length);
        stream.Flush();
    }

    private object Request(Stopwatch clock, string method, string parameters = null)
    {
        if (closed) throw new EndOfStreamException();
        replied = false;
        result = null;
        Send("{\"jsonrpc\":\"2.0\",\"id\":" + (++id).ToString(CultureInfo.InvariantCulture) +
             ",\"method\":\"" + method + "\"" + (parameters == null ? "" : ",\"params\":" + parameters) + "}");
        while (!replied && !closed)
        {
            long remaining = TimeoutMs - clock.ElapsedMilliseconds;
            if (remaining <= 0) throw new TimeoutException();
            Monitor.Wait(gate, (int)remaining);
        }
        if (clock.ElapsedMilliseconds >= TimeoutMs) throw new TimeoutException();
        var response = result;
        result = null;
        return response ?? throw new InvalidDataException();
    }

    private async Task Receive(StreamReader reader)
    {
        try
        {
            using (reader)
            {
                string line;
                while ((line = await reader.ReadLineAsync().ConfigureAwait(false)) != null)
                {
                    object message;
                    try { message = J.Parse(line); }
                    catch (FormatException) { continue; }
                    var method = J.Get(message, "method");
                    if (method != null)
                    {
                        if (updated != null && method is "account/rateLimits/updated")
                        {
                            // 진행 중인 요청보다 먼저 온 갱신으로 새 응답을 덮어쓰지 않습니다.
                            lock (gate)
                                if (closed || id < 2 || !replied) continue;
                            updated(J.Get(message, "params.rateLimits"));
                        }
                        continue;
                    }
                    lock (gate)
                    {
                        if (closed) return;
                        if (replied || !Equals(J.Get(message, "id"), (double)id)) continue;
                        result = J.Get(message, "error") == null ? J.Get(message, "result") : null;
                        replied = true;
                        Monitor.PulseAll(gate);
                    }
                }
            }
        }
        catch (IOException) { }
        finally
        {
            lock (gate)
            {
                closed = true;
                Monitor.PulseAll(gate);
            }
        }
    }

    private static async Task Drain(StreamReader reader)
    {
        try
        {
            using (reader)
                await reader.BaseStream.CopyToAsync(Stream.Null, 4096).ConfigureAwait(false);
        }
        catch (IOException) { }
    }

    public void Dispose()
    {
        lock (gate)
        {
            if (disposed) return;
            disposed = closed = true;
            result = null;
            Monitor.PulseAll(gate);
        }
        using (child)
        using (job)
        {
            if (job == null) return;
            try { child.StandardInput.Close(); }
            catch (IOException) { }
            if (replied) child.WaitForExit(80);
        }
    }
}
