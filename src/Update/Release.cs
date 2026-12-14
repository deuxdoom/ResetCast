using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Security.Cryptography;
using System.Threading;

namespace ResetCast.Updates;

// GitHub의 최신 정식 릴리스에서 ResetCast.exe 하나만 받아 같은 폴더에서 교체합니다.
internal sealed class Release
{
    internal const string Page = "https://github.com/deuxdoom/ResetCast/releases/latest";
    private const string Signal = @"Local\ResetCast.Updated.";
    internal static readonly Version Current = typeof(Release).Assembly.GetName().Version;
    internal string Version, Url, Hash, Notes;
    internal long Size;

    // 받지 못하면 failed가 참입니다. 릴리스가 아직 없거나 새 버전이 아니면 null입니다.
    internal static Release Latest(out bool failed)
    {
        using var http = new Http("https://api.github.com");
        string json = http.Get("/repos/deuxdoom/ResetCast/releases/latest");
        failed = json == null && http.StatusCode != 404;
        try { return json == null ? null : Parse(json); }
        catch (FormatException) { failed = true; return null; }
    }

    // 정식 릴리스의 vX.Y.Z 태그가 지금보다 높고, GitHub가 계산한 SHA-256이 있는 파일만 받습니다.
    internal static Release Parse(string json)
    {
        object root = J.Parse(json);
        string tag = J.Get(root, "tag_name") as string;
        if (tag == null || J.Get(root, "draft") is not bool draft || J.Get(root, "prerelease") is not bool preview)
            throw new FormatException();
        if (draft || preview ||
            tag.Length < 6 || tag[0] != 'v' || !System.Version.TryParse(tag.Substring(1), out var latest) ||
            latest.Build < 0 || latest.Revision >= 0 || latest.ToString() != tag.Substring(1) ||
            latest <= new Version(Current.Major, Current.Minor, Current.Build)) return null;
        string url = "https://github.com/deuxdoom/ResetCast/releases/download/" + tag + "/ResetCast.exe";
        for (int i = 0; J.Get(root, "assets." + i) is Dictionary<string, object> asset; i++)
        {
            string digest = J.Get(asset, "digest") as string;
            if (J.Get(asset, "name") as string == "ResetCast.exe" && J.Get(asset, "state") as string == "uploaded" &&
                J.Get(asset, "browser_download_url") as string == url && J.Get(asset, "size") is double size &&
                size > 0 && size <= 1 << 24 && size == (long)size && ValidDigest(digest))
                return new Release
                {
                    Version = tag.Substring(1), Url = url, Size = (long)size,
                    Hash = digest.Substring(7).ToLowerInvariant(), Notes = J.Get(root, "body") as string
                };
        }
        // 더 높은 정식 버전이 있지만 검증할 파일이 없으면 '최신'으로 안내하지 않습니다.
        throw new FormatException();
    }

    private static bool ValidDigest(string digest)
    {
        if (digest?.Length != 71 || !digest.StartsWith("sha256:", StringComparison.Ordinal)) return false;
        for (int i = 7; i < digest.Length; i++)
            if (!Uri.IsHexDigit(digest[i])) return false;
        return true;
    }

    // 변경 이력의 '- **기능명** 설명' 줄을 링크 문법 없이 순서대로 돌려줍니다.
    // 영어 화면에서는 한글이 든 항목을 건너뜁니다.
    internal List<string> Highlights(bool korean)
    {
        var list = new List<string>();
        foreach (string raw in (Notes ?? "").Split('\n'))
        {
            string line = raw.Trim();
            int end = line.StartsWith("- **", StringComparison.Ordinal) ? line.IndexOf("**", 4, StringComparison.Ordinal) : -1;
            if (end < 5 || line.Length > 2048) continue;
            line = Plain(line.Substring(4, end - 4)) + "  " + Plain(line.Substring(end + 2)).Trim(' ', '　');
            bool hangul = false;
            foreach (char c in line) hangul |= c is >= '가' and <= '힣';
            if (korean || !hangul) list.Add(line);
            if (list.Count == 3) break;
        }
        return list;
    }

    private static string Plain(string text)
    {
        for (int open; (open = text.IndexOf('[')) >= 0;)
        {
            int middle = text.IndexOf("](", open, StringComparison.Ordinal), close = middle < 0 ? -1 : text.IndexOf(')', middle);
            if (close < 0) break;
            text = text.Substring(0, open) + text.Substring(open + 1, middle - open - 1) + text.Substring(close + 1);
        }
        return text.Replace("**", "").Replace("`", "");
    }

    // github.com에서 GitHub 파일 서버로 넘어가는 HTTPS 경로만 따라가며 크기와 해시를 확인합니다.
    internal void Fetch(string path, Action<int> progress, CancellationToken cancel)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        deadline.CancelAfter(30000);
        var uri = new Uri(Url);
        for (int hop = 0; hop < 5; hop++)
        {
            deadline.Token.ThrowIfCancellationRequested();
            if (uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || uri.UserInfo.Length > 0 || uri.Host is not
                ("github.com" or "objects.githubusercontent.com" or "release-assets.githubusercontent.com")) break;
            var request = WebRequest.CreateHttp(uri);
            request.UserAgent = Http.Agent;
            request.AllowAutoRedirect = false;
            request.Timeout = request.ReadWriteTimeout = 30000;
            using var abort = deadline.Token.Register(request.Abort);
            using var response = Http.Open(request);
            if ((int)response.StatusCode is 301 or 302 or 303 or 307 or 308)
            {
                uri = new Uri(uri, response.Headers[HttpResponseHeader.Location]);
                continue;
            }
            if (response.StatusCode != HttpStatusCode.OK) throw new WebException();
            using var input = response.GetResponseStream();
            using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
            using var sha = SHA256.Create();
            byte[] block = new byte[65536];
            long total = 0;
            for (int count; (count = input.Read(block, 0, block.Length)) > 0;)
            {
                deadline.Token.ThrowIfCancellationRequested();
                if ((total += count) > Size) throw new InvalidDataException();
                output.Write(block, 0, count);
                sha.TransformBlock(block, 0, count, null, 0);
                progress((int)(total * 100 / Size));
            }
            sha.TransformFinalBlock(block, 0, 0);
            if (total == Size && BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant() == Hash) return;
            throw new InvalidDataException();
        }
        throw new WebException();
    }

    // 해시가 맞아도 이 릴리스 버전의 ResetCast 실행 파일인지 한 번 더 확인합니다.
    internal bool Check(string path)
    {
        var info = FileVersionInfo.GetVersionInfo(path);
        return info.ProductName == "ResetCast" && info.ProductVersion == Version;
    }

    // 실행 중인 exe는 지울 수 없어도 이름은 바꿀 수 있습니다. 실패하면 원래 이름으로 되돌립니다.
    internal static void Replace(string exe, string fresh)
    {
        string old = exe + ".old";
        File.Delete(old);
        File.Move(exe, old);
        try { File.Move(fresh, exe); }
        catch { File.Move(old, exe); throw; }
    }

    // 새 버전이 30초 안에 시작 신호를 보내야 교체를 확정하고, 아니면 이전 버전을 되돌려 놓습니다.
    internal static bool Restart(string exe)
    {
        int pid;
        using (var self = Process.GetCurrentProcess()) pid = self.Id;
        using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, Signal + pid);
        Process child = null;
        try
        {
            // 셸로 시작해야 위젯이 연 파이프와 같은 상속 가능 핸들이 새 버전에 넘어가지 않습니다.
            child = Process.Start(exe, "--updated " + pid);
            for (int i = 0; i < 300 && !child.HasExited; i++)
                if (ready.WaitOne(100)) return true;
            if (!child.HasExited) child.Kill();
            child.WaitForExit(5000);
        }
        catch (Exception error) when (error is Win32Exception or InvalidOperationException) { }
        finally { child?.Dispose(); }
        Retry(() => File.Delete(exe), 50);
        File.Move(exe + ".old", exe);
        return false;
    }

    // 새 버전은 이전 프로세스에 시작을 알린 뒤, 그 프로세스가 끝나야 단일 실행 검사를 통과합니다.
    internal static bool Arrive(string pid)
    {
        try
        {
            using var ready = EventWaitHandle.OpenExisting(Signal + pid);
            using var old = Process.GetProcessById(int.Parse(pid));
            ready.Set();
            old.WaitForExit(30000);
            return true;
        }
        catch (Exception error) when (error is WaitHandleCannotBeOpenedException or ArgumentException
                                      or FormatException or OverflowException or UnauthorizedAccessException) { return false; }
    }

    // 지난 교체에서 남은 이전 버전과 내려받다 중단한 파일을 지웁니다.
    internal static void Clean(string exe, bool updated)
    {
        Retry(() => File.Delete(exe + ".new"), 1);
        Retry(() => File.Delete(exe + ".old"), updated ? 30 : 1);
    }

    private static void Retry(Action action, int tries)
    {
        for (int i = 0; i < tries; i++)
        {
            try { action(); return; }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException) { Thread.Sleep(100); }
        }
    }
}
