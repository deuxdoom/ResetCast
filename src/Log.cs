using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace ResetCast;

internal enum LogEvent
{
    NetworkError, HttpError, InvalidResponse, SettingsError, StateError, CodexError
}

internal sealed class Log
{
    private const int Limit = 256 * 1024;
    private readonly string path;
    private readonly string previous;
    private readonly object gate = new object();

    internal Log(string directory)
    {
        path = Path.Combine(directory, "log.txt");
        previous = Path.Combine(directory, "log.old.txt");
    }

    // 일반 진단에는 원문, 예외 메시지, 인증 헤더, 계정 식별자를 받지 않습니다.
    internal bool Write(LogEvent kind, int httpStatus = 0)
    {
        string text = kind.ToString();
        if (httpStatus >= 100 && httpStatus <= 599)
            text += " " + httpStatus.ToString(CultureInfo.InvariantCulture);
        return Append(text);
    }

    // 공개 API의 첫 Watch 표본만 허용합니다. 개인 한도 응답에는 사용하지 않습니다.
    internal void CaptureWatch(IniFile state, ResetFeed feed, object json, string body)
    {
        string key;
        if (feed == ResetFeed.Push && J.Get(json, "alert.kind") is "watch")
            key = "WatchCaptured";
        else if (feed == ResetFeed.Forecast && J.Get(json, "official_signal") is Dictionary<string, object>)
            key = "SignalCaptured";
        else return;
        if (state[key] == "1" || Sensitive(json) || !Append("Watch " + body)) return;
        state[key] = "1";
        try { state.Save(); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Write(LogEvent.StateError);
        }
    }

    private static bool Sensitive(object value)
    {
        if (value is Dictionary<string, object> map)
        {
            foreach (var item in map)
            {
                string key = item.Key.Replace("_", "").Replace("-", "").ToLowerInvariant();
                if (key.Contains("accountid") || key.Contains("authorization") || key.Contains("apikey") ||
                    (key.Contains("token") && key != "waittoken" && key != "modeltoken") || Sensitive(item.Value))
                    return true;
            }
        }
        else if (value is List<object> items)
        {
            foreach (var item in items)
                if (Sensitive(item)) return true;
        }
        else if (value is string text)
            return text.IndexOf("Bearer ", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   text.IndexOf("acct_", StringComparison.OrdinalIgnoreCase) >= 0;
        return false;
    }

    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false);

    private bool Append(string text)
    {
        lock (gate)
        {
            string line = DateTime.UtcNow.ToString("u", CultureInfo.InvariantCulture) + " " + text + Environment.NewLine;
            int bytes = Utf8.GetByteCount(line);
            if (bytes > Limit) return false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                var file = new FileInfo(path);
                if (file.Exists && file.Length + bytes > Limit)
                {
                    File.Delete(previous);
                    File.Move(path, previous);
                }
                File.AppendAllText(path, line, Utf8);
                return true;
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                return false;
            }
        }
    }
}
