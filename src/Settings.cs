using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace ResetCast;

internal sealed class Settings
{
    internal readonly IniFile Config;
    internal readonly IniFile State;
    internal readonly Log Log;

    internal static int ChannelSeconds(IniFile config) =>
        int.TryParse(config?["ChannelSeconds"], out int s) && s is 0 or 10 or 15 or 30 or 60 ? s : 15;

    internal Settings() : this(AppDomain.CurrentDomain.BaseDirectory,
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)) { }

    internal Settings(string exeDir, string local)
    {
        string path = Path.Combine(exeDir, "ResetCast.ini");
        Config = new IniFile(path);
        if (Config.Empty)
        {
            Config["Size"] = "100";
            Config["TopMost"] = "true";
            Config["PetMode"] = "false";
            Config["ChannelSeconds"] = "15";
            Config["IdlePlay"] = "true";
            Config["ClockMode"] = "rotate";
            Config["WeatherCity"] = "";
            Config["WeatherLat"] = "";
            Config["WeatherLon"] = "";
            Config["WeatherZone"] = "";
            Config["Sound"] = "true";
            Config["WindowsNotifications"] = "true";
            Config["ForecastAlerts"] = "true";
            Config["ForecastThreshold"] = "70";
            Config["CodexKeepAlive"] = "false";
            Config["CodexPath"] = "";
            Config["WhamFallback"] = "false";
            Config["Ntfy"] = "false";
            Config["NtfyTopic"] = "";
            Config["UpdateCheck"] = "true";
            Config.Save();
        }

        // 사용자별 알림 이력과 진단 정보는 실행 파일을 공유해도 섞이지 않게 분리합니다.
        string dir = Path.Combine(local, "ResetCast");
        State = new IniFile(Path.Combine(dir, "state.ini"));
        Log = new Log(dir);
    }
}

// 한 줄에 키 하나를 저장합니다. 기존 주석과 알 수 없는 키를 그대로 둡니다.
internal sealed class IniFile
{
    private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);
    private readonly string path;
    private readonly List<string> lines;
    private bool dirty;

    internal IniFile(string path = null)
    {
        this.path = path;
        lines = File.Exists(path) ? new List<string>(File.ReadAllLines(path, Utf8)) : new List<string>();
    }

    internal bool Empty => lines.Count == 0;

    internal bool Enabled(string key) =>
        this[key] != "0" && !string.Equals(this[key], "false", StringComparison.OrdinalIgnoreCase);

    // 설정과 관측 기준선은 남겨 두고 표시 이력만 최근 256건으로 제한합니다.
    internal void Remember(string key)
    {
        lock (lines)
        {
            this[key] = "shown";
            int count = 0;
            for (int i = lines.Count - 1; i >= 0; i--)
            {
                string line = lines[i];
                int colon = line.IndexOf(':');
                if (colon > 0 && line.EndsWith("=shown", StringComparison.Ordinal) &&
                    line.Substring(0, colon) is "reset" or "watch" or "soon" or "forecast" or "personal" or
                    "before" or "spare" or "credit" or "grant" && ++count > 256) lines.RemoveAt(i);
            }
        }
    }

    private int Find(string key)
    {
        if (string.IsNullOrWhiteSpace(key) || key != key.Trim() || key[0] is ';' or '#' ||
            key.Contains("=") || key.Contains("\n") || key.Contains("\r"))
            throw new ArgumentException(nameof(key));
        for (int i = lines.Count - 1; i >= 0; i--)
        {
            int split = lines[i].IndexOf('=');
            if (split > 0 && string.Equals(lines[i].Substring(0, split).Trim(), key, StringComparison.OrdinalIgnoreCase))
                return i;
        }
        return -1;
    }

    internal string this[string key]
    {
        get
        {
            lock (lines)
            {
                int i = Find(key);
                return i < 0 ? null : lines[i].Substring(lines[i].IndexOf('=') + 1).Trim();
            }
        }
        set
        {
            if (value == null || value.Contains("\r") || value.Contains("\n"))
                throw new ArgumentException(nameof(value));
            lock (lines)
            {
                int i = Find(key);
                string line = key + "=" + value.Trim();
                if (i < 0) lines.Add(line);
                else if (lines[i] == line) return;
                else lines[i] = line;
                dirty = true;
            }
        }
    }

    internal void Save()
    {
        lock (lines)
        {
            if (!dirty || path == null) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            // 같은 볼륨에서 교체해야 저장 도중 종료돼도 이전 알림 상태가 보존됩니다.
            string temp = path + "." + Path.GetRandomFileName() + ".tmp";
            try
            {
                File.WriteAllLines(temp, lines, Utf8);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
                dirty = false;
            }
            finally
            {
                if (File.Exists(temp)) File.Delete(temp);
            }
        }
    }
}
