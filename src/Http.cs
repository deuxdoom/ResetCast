using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Cache;
using System.Text;
using System.Threading;

namespace ResetCast;

// 같은 사이트의 모든 경로가 이 인스턴스의 대기 시간을 공유합니다.
internal sealed class Http : IDisposable
{
    private const int TimeoutMs = 10000;
    private static readonly RequestCachePolicy NoCache = new RequestCachePolicy(RequestCacheLevel.NoCacheNoStore);
    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
    internal static readonly string Agent = "ResetCast/" + typeof(Http).Assembly.GetName().Version.ToString(3)
                                         + " (+https://github.com/deuxdoom/ResetCast)";
    private readonly Uri origin;
    private readonly HttpTiming timing = new HttpTiming();
    private readonly Stopwatch elapsed = new Stopwatch();
    private readonly TimeSpan minimum;
    private HttpWebRequest active;
    private bool stopped;
    private TimeSpan delay;

    static Http()
    {
        try { ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12 | SecurityProtocolType.Tls13; }
        catch (NotSupportedException) { ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12; }
    }

    internal Http(string origin)
    {
        this.origin = new Uri(origin);
        if (this.origin.Host == "codex-reset.com") minimum = TimeSpan.FromMinutes(1);
    }

    internal int StatusCode { get; private set; }
    internal string PublishedCheckedAt { get; private set; }
    internal TimeSpan? ClockOffset => timing.ClockOffset;
    internal void ClockChanged() => timing.ClockOffset = null;
    internal TimeSpan RetryAfter
    {
        get
        {
            lock (timing)
            {
                TimeSpan remaining = delay - elapsed.Elapsed;
                return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
            }
        }
    }

    // 작업 스레드에서 호출합니다. 요청 중이거나 대기 중이면 새 연결을 만들지 않습니다.
    internal string Get(string path, string bearer = null, byte[] message = null)
    {
        var uri = new Uri(origin, path);
        if (uri.Scheme != origin.Scheme || uri.Host != origin.Host || uri.Port != origin.Port)
            throw new ArgumentException(nameof(path));
        HttpWebRequest request;
        lock (timing)
        {
            if (stopped || active != null || elapsed.Elapsed < delay) return null;
            request = WebRequest.CreateHttp(uri);
            request.UserAgent = Agent;
            request.CachePolicy = NoCache;
            request.AllowAutoRedirect = false;
            request.AutomaticDecompression = DecompressionMethods.GZip;
            request.Timeout = request.ReadWriteTimeout = TimeoutMs;
            active = request;
            StatusCode = 0;
            PublishedCheckedAt = null;
            delay = minimum;
            elapsed.Restart();
        }
        try
        {
            // 느린 응답이 조금씩 도착해도 읽기 전체에 제한 시간을 적용합니다.
            using var timeout = new Timer(r => ((HttpWebRequest)r).Abort(), request, TimeoutMs, Timeout.Infinite);
            if (bearer != null)
            {
                if (uri.Scheme != Uri.UriSchemeHttps || uri.Host != "chatgpt.com" || uri.Port != 443 || message != null ||
                    path is not ("/backend-api/wham/usage" or "/backend-api/wham/rate-limit-reset-credits"))
                    throw new ArgumentException(nameof(path));
                request.Headers[HttpRequestHeader.Authorization] = "Bearer " + bearer;
            }
            if (message != null)
            {
                if (uri.Scheme != Uri.UriSchemeHttps || uri.Host != "ntfy.sh" || uri.Port != 443)
                    throw new ArgumentException(nameof(path));
                request.Method = "POST";
                request.ContentType = "text/plain; charset=utf-8";
                request.ContentLength = message.Length;
                using var output = request.GetRequestStream();
                output.Write(message, 0, message.Length);
            }
            DateTimeOffset start = DateTimeOffset.UtcNow;
            using var response = Open(request);
            var headers = response.Headers;
            lock (timing)
            {
                StatusCode = (int)response.StatusCode;
                PublishedCheckedAt = headers["x-published-checked-at"];
                TimeSpan wait = timing.Observe(StatusCode, start, DateTimeOffset.UtcNow,
                                               headers[HttpResponseHeader.Date], headers[HttpResponseHeader.RetryAfter]);
                delay = wait > minimum ? wait : minimum;
                elapsed.Restart();
            }
            if (StatusCode != 200) return null;
            using var stream = response.GetResponseStream();
            return Read(stream);
        }
        catch (Exception error) when (error is WebException or IOException or InvalidDataException
                                     or DecoderFallbackException or InvalidOperationException)
        {
            return null;
        }
        finally
        {
            lock (timing) active = null;
        }
    }

    public void Dispose()
    {
        HttpWebRequest request;
        lock (timing)
        {
            if (stopped) return;
            stopped = true;
            request = active;
        }
        request?.Abort();
    }

    internal static HttpWebResponse Open(HttpWebRequest request)
    {
        try { return (HttpWebResponse)request.GetResponse(); }
        catch (WebException error) when (error.Response is HttpWebResponse response)
        {
            // 429와 5xx도 헤더를 처리하고 호출부의 using에서 응답을 닫습니다.
            return response;
        }
    }

    private static string Read(Stream stream)
    {
        using var data = new MemoryStream();
        byte[] block = new byte[8192];
        int count;
        while ((count = stream.Read(block, 0, block.Length)) != 0)
        {
            if (data.Length + count > 1024 * 1024) return null;
            data.Write(block, 0, count);
        }
        byte[] bytes = data.GetBuffer();
        int skip = data.Length >= 3 && bytes[0] == 0xef && bytes[1] == 0xbb && bytes[2] == 0xbf ? 3 : 0;
        return Utf8.GetString(bytes, skip, (int)data.Length - skip);
    }
}

internal sealed class HttpTiming
{
    private int backoff;
    // 화면을 그리는 동안 첫 HTTP 요청의 초기화나 응답 헤더 처리를 기다리지 않습니다.
    private long offset = long.MinValue;
    internal TimeSpan? ClockOffset
    {
        get
        {
            long ticks = Interlocked.Read(ref offset);
            return ticks == long.MinValue ? null : TimeSpan.FromTicks(ticks);
        }
        set => Interlocked.Exchange(ref offset, value?.Ticks ?? long.MinValue);
    }

    private static bool Date(string value, out DateTimeOffset date) =>
        DateTimeOffset.TryParseExact(value, "r", CultureInfo.InvariantCulture,
                                     DateTimeStyles.AssumeUniversal, out date);

    internal TimeSpan Observe(int status, DateTimeOffset start, DateTimeOffset received,
                              string date, string retryAfter)
    {
        if (Date(date, out var server))
            ClockOffset = server - start.AddTicks((received - start).Ticks / 2);
        else
            server = received;

        if (status >= 500 && status < 600)
        {
            backoff = backoff == 0 ? 60 : Math.Min(600, backoff * 2);
            return TimeSpan.FromSeconds(backoff);
        }
        backoff = 0;
        if (status != 429) return TimeSpan.Zero;
        if (uint.TryParse(retryAfter, NumberStyles.None, CultureInfo.InvariantCulture, out uint seconds))
            return TimeSpan.FromSeconds(seconds);
        if (Date(retryAfter, out var until))
            return until > server ? until - server : TimeSpan.Zero;
        return TimeSpan.FromSeconds(60);
    }
}
