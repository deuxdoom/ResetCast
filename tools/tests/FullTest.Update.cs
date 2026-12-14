using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Net;
using System.Reflection;
using ResetCast.Updates;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    private const string Digest = "sha256:ABCDEF0123456789abcdef0123456789abcdef0123456789abcdef0123456789";
    private const string Notes = "**요약**\\n### ✨ 새 기능\\n\\n- **한도 위젯**\\u3000작은 TV에서 [남은 한도](https://x.test)를 봅니다.\\n" +
        "- **[웹 체험](https://y.test)**\\u3000설치 없이 TV를 조작합니다.\\n- 형식이 다른 줄\\n- **Pet mode**\\u3000The TV turns into a pet.\\n" +
        "- **리셋 예고**\\u3000남은 시간을 표시합니다.\\n\\n| 파일 | SHA-256 |";

    private static string ReleaseJson(string tag, string flags = "false,\"prerelease\":false", string name = "ResetCast.exe",
                                      string digest = Digest,
                                      string repo = "deuxdoom/ResetCast", string notes = Notes) =>
        "{\"tag_name\":\"" + tag + "\",\"draft\":" + flags + ",\"body\":\"" + notes + "\"," +
        "\"assets\":[{\"name\":\"SHA256SUMS.txt\",\"state\":\"uploaded\",\"size\":80}," +
        "{\"name\":\"" + name + "\",\"state\":\"uploaded\",\"size\":161280,\"digest\":\"" + digest + "\"," +
        "\"browser_download_url\":\"https://github.com/" + repo + "/releases/download/" + tag + "/ResetCast.exe\"}]}";

    private static void UpdateChecks(string preview)
    {
        var found = Release.Parse(ReleaseJson("v9.9.9"));
        Require(found?.Version == "9.9.9" && found.Size == 161280 && found.Hash == Digest.Substring(7).ToLowerInvariant() &&
                found.Url == "https://github.com/deuxdoom/ResetCast/releases/download/v9.9.9/ResetCast.exe", "newer release");
        string current = "v" + Release.Current.ToString(3);
        foreach (string json in new[]
                 {
                     ReleaseJson(current), ReleaseJson("v0.9.9"), ReleaseJson("v9.9"), ReleaseJson("v09.9.9"),
                     ReleaseJson("v9.9.9-beta"), ReleaseJson("9.9.9"), ReleaseJson("v9.9.9.1"),
                     ReleaseJson("v9.9.9", "true,\"prerelease\":false"), ReleaseJson("v9.9.9", "false,\"prerelease\":true")
                 })
            Require(Release.Parse(json) == null, "release filter");
        foreach (string broken in new[]
                 {
                     "{", "{}", "null", ReleaseJson("v9.9.9", digest: Digest.Replace("A", "G")),
                     ReleaseJson("v9.9.9").Replace("161280", "1.5"), ReleaseJson("v9.9.9").Replace("161280", "0"),
                     ReleaseJson("v9.9.9").Replace("uploaded", "pending"),
                     ReleaseJson("v9.9.9", name: "ResetCast.zip"), ReleaseJson("v9.9.9", digest: "sha512:00"),
                     ReleaseJson("v9.9.9", repo: "someone/ResetCast")
                 })
        {
            try { Release.Parse(broken); }
            catch (FormatException) { continue; }
            throw new InvalidDataException("broken release metadata accepted");
        }

        var korean = found.Highlights(true);
        Require(korean.Count == 3 && korean[0] == "한도 위젯  작은 TV에서 남은 한도를 봅니다." &&
                korean[1] == "웹 체험  설치 없이 TV를 조작합니다." && korean[2] == "Pet mode  The TV turns into a pet.",
                "release highlights");
        var english = found.Highlights(false);
        Require(english.Count == 1 && english[0] == korean[2], "english highlights");
        UpdateClosing(found);

        string exe = typeof(Release).Assembly.Location;
        Release ForFile(string path)
        {
            using var sha = System.Security.Cryptography.SHA256.Create();
            return new Release
            {
                Hash = BitConverter.ToString(sha.ComputeHash(File.ReadAllBytes(path))).Replace("-", "").ToLowerInvariant(),
                Size = new FileInfo(path).Length, Version = Release.Current.ToString(3)
            };
        }
        var local = ForFile(exe);
        Require(local.Check(exe), "downloaded version");
        local.Version = "9.9.9";
        Require(!local.Check(exe), "version mismatch");
        local.Version = Release.Current.ToString(3);
        local.Size++;
        Require(!local.Check(exe), "wrong length");
        local.Size--;
        local.Hash = new string('0', 64);
        Require(!local.Check(exe), "wrong SHA-256");

        string dir = Path.Combine(Path.GetTempPath(), "ResetCast-" + Guid.NewGuid().ToString("N"));
        string app = Path.Combine(dir, "ResetCast.exe"), fresh = app + ".new";
        Directory.CreateDirectory(dir);
        try
        {
            Require(!ForFile(WriteText(fresh, "not an exe")).Check(fresh), "non executable");
            foreach (string url in new[] { "http://github.com/x", "https://example.com/x", "https://github.com:444/x",
                                           "https://user@github.com/x" })
            {
                File.Delete(fresh);
                try
                {
                    new Release { Url = url, Size = 1 }.Fetch(fresh, _ => { }, default);
                    throw new InvalidDataException("download host accepted");
                }
                catch (WebException) { Require(!File.Exists(fresh), "no request"); }
            }

            try
            {
                found.Fetch(fresh, _ => { }, new System.Threading.CancellationToken(true));
                throw new InvalidDataException("cancelled download started");
            }
            catch (OperationCanceledException) { Require(!File.Exists(fresh), "cancel before request"); }

            WriteText(app, "old");
            WriteText(fresh, "new");
            Release.Replace(app, fresh);
            Require(File.ReadAllText(app) == "new" && File.ReadAllText(app + ".old") == "old" && !File.Exists(fresh),
                    "swap files");
            WriteText(fresh, "partial");
            try { Release.Replace(app, fresh); throw new Exception("overwrote backup"); }
            catch (IOException) { }
            Require(Release.Restore(app) && !File.Exists(app + ".old") && File.ReadAllText(app) == "old", "restore");
            File.Delete(fresh);
            try
            {
                Release.Replace(app, fresh);
                throw new InvalidDataException("missing download swapped");
            }
            catch (FileNotFoundException) { }
            Require(File.ReadAllText(app) == "old" && !File.Exists(app + ".old"), "swap rollback");
            File.Copy(exe, fresh);
            local = ForFile(fresh);
            Require(!local.Restart(app, fresh, stage =>
            {
                Require(stage == 3, "pre-launch");
                File.WriteAllText(app, "replaced");
            }) && File.ReadAllText(app) == "old", "recheck after swap");
        }
        finally
        {
            // 교체한 파일의 삭제가 늦게 끝나는 경우에만 잠시 기다립니다. 계속 실패하면 검사를 실패시킵니다.
            for (int attempt = 0; Directory.Exists(dir); attempt++)
            {
                try { Directory.Delete(dir, true); break; }
                catch (IOException) when (attempt < 5) { System.Threading.Thread.Sleep(100); }
            }
        }

        if (preview == null) return;
        var prior = CultureInfo.CurrentUICulture;
        var percent = typeof(UpdateWindow).GetField("percent", BindingFlags.NonPublic | BindingFlags.Instance);
        int[][] states = { new[] { 0, -1 }, new[] { 1, -1 }, new[] { 2, -1 }, new[] { 3, 0 }, new[] { 3, 3 },
                           new[] { 4, 2 }, new[] { 4, -1 } };
        using var sheet = new Bitmap(760 + 30, states.Length * 278 + 10, PixelFormat.Format32bppPArgb);
        using var page = Graphics.FromImage(sheet);
        page.Clear(Color.FromArgb(0xee, 0xf2, 0xf7));
        try
        {
            for (int column = 0; column < 2; column++)
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(column == 0 ? "ko-KR" : "en-US");
                for (int row = 0; row < states.Length; row++)
                {
                    using var window = new UpdateWindow(states[row][0] is 0 or 2 || states[row][1] < 0 && states[row][0] == 4 ? null : found, null);
                    using var tile = new Bitmap(380, 268, PixelFormat.Format32bppPArgb);
                    using (var g = Graphics.FromImage(tile))
                    {
                        window.Set(states[row][0], states[row][1]);
                        percent.SetValue(window, 60);
                        window.Draw(g);
                    }
                    page.DrawImage(tile, 10 + column * 390, 10 + row * 278);
                }
            }
        }
        finally { CultureInfo.CurrentUICulture = prior; }
        sheet.Save(preview, ImageFormat.Png);
    }

    // README와 소개 페이지용으로 새 버전 안내와 교체 중 화면을 2배 크기로 나란히 그립니다.
    private static void UpdateImages(string dir)
    {
        // 영어 화면은 한글이 든 줄을 걸러 내므로 언어마다 예시 노트를 따로 둡니다.
        string ko = "- **알림 문구**\\u3000예고 시간 안내를 더 짧게 다듬었습니다.\\n" +
            "- **펫 모드**\\u3000대기 동작이 더 자연스러워졌습니다.\\n- **안정성**\\u3000절전에서 복귀한 뒤 더 빨리 다시 확인합니다.";
        string en = "- **Alerts**\\u3000Heads-up times read shorter.\\n" +
            "- **Pet mode**\\u3000Idle moves look more natural.\\n- **Stability**\\u3000Rechecks sooner after sleep.";
        var prior = CultureInfo.CurrentUICulture;
        try
        {
            foreach (string locale in new[] { "ko-KR", "en-US" })
            {
                var current = Release.Current;
                string tag = "v" + new Version(current.Major, current.Minor, current.Build + 1);
                var release = Release.Parse(ReleaseJson(tag, notes: locale == "ko-KR" ? ko : en));
                Require(release != null, "update image release");
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
                using var sheet = new Bitmap(1568, 536, PixelFormat.Format32bppPArgb);
                using (var page = Graphics.FromImage(sheet))
                    foreach (int phase in new[] { 1, 3 })
                    {
                        using var window = new UpdateWindow(release, null);
                        using var tile = new Bitmap(760, 536, PixelFormat.Format32bppPArgb);
                        using (var g = Graphics.FromImage(tile))
                        {
                            g.ScaleTransform(2, 2);
                            window.Set(phase, phase == 1 ? -1 : 2);
                            window.Draw(g);
                        }
                        page.DrawImageUnscaled(tile, phase == 1 ? 0 : 808, 0);
                    }
                sheet.Save(Path.Combine(dir, locale == "ko-KR" ? "update-ko.png" : "update.png"), ImageFormat.Png);
            }
        }
        finally { CultureInfo.CurrentUICulture = prior; }
    }

    private static void UpdateClosing(Release release)
    {
        const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Instance;
        var type = typeof(UpdateWindow);
        var open = type.GetField("open", BindingFlags.Static | BindingFlags.NonPublic);
        Require(!UpdateWindow.DeferExit(), "normal exit");
        using var window = new UpdateWindow(release, null);
        open.SetValue(null, window);
        try
        {
            foreach (int step in new[] { 0, 1, 2, 3 })
            {
                using var cancel = new System.Threading.CancellationTokenSource();
                type.GetField("cancel", flags).SetValue(window, cancel);
                window.Set(3, step);
                var closing = new System.Windows.Forms.FormClosingEventArgs(System.Windows.Forms.CloseReason.UserClosing, false);
                type.GetMethod("OnFormClosing", flags).Invoke(window, new object[] { closing });
                Require(closing.Cancel && cancel.IsCancellationRequested == (step == 0), "close during update");
                Require(UpdateWindow.DeferExit() && cancel.IsCancellationRequested == (step == 0), "tray exit during update");
            }
        }
        finally { open.SetValue(null, null); }
    }

    private static string WriteText(string path, string text)
    {
        File.WriteAllText(path, text);
        return path;
    }
}
