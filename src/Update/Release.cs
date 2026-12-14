using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Threading;

namespace ResetCast.Updates;

// GitHub의 최신 정식 릴리스에서 ResetCast.exe 하나만 받아 같은 폴더에서 교체합니다.
internal sealed partial class Release
{
    internal const string Repository = "https://github.com/deuxdoom/ResetCast";
    internal const string Page = Repository + "/releases/latest";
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

    // GitHub 파일 서버로 넘어가는 HTTPS 경로만 따릅니다. 해시는 저장한 파일을 다시 열어 확인합니다.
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
            byte[] block = new byte[65536];
            long total = 0;
            for (int count; (count = input.Read(block, 0, block.Length)) > 0;)
            {
                deadline.Token.ThrowIfCancellationRequested();
                if ((total += count) > Size) throw new InvalidDataException();
                output.Write(block, 0, count);
                progress((int)(total * 100 / Size));
            }
            if (total == Size) return;
            throw new InvalidDataException();
        }
        throw new WebException();
    }
}
