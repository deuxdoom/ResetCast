using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using ResetCast.Tv;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    internal static void Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "app-server") { TestServer(); return; }
        if (SelfTest.Run() != 0) throw new InvalidDataException("fixtures");
        if (args.Length == 1 && args[0] == "--tray-test") { TrayChecks(); return; }
        Licenses();
        Font();
        Json();
        Timing();
        GlobalChecks();
        PersonalChecks();
        AlertChecks();
        Extras();
        SettingsChecks();
        IdleChecks();
        ClockChecks();
        ResetDisplayChecks();
        RefillChecks();
        UpdateChecks(args.Length == 2 && args[0] == "--update-preview" ? args[1] : null);
        if (args.Length == 2 && args[0] == "--update-images") UpdateImages(args[1]);
        Television(args.Length == 2 && args[0] is "--preview" or "--preview-ko" ? args[1] : null,
                   args.Length > 0 && args[0] == "--preview-ko");
        PetChecks(args.Length == 2 && args[0] == "--pet" ? args[1] : null);
        foreach (bool landed in new[] { false, true })
        {
            var pcm = Chime.Render(landed);
            Require(pcm.Length == (landed ? 25324 : 11564) && BitConverter.ToInt32(pcm, 40) == pcm.Length - 44
                && BitConverter.ToInt16(pcm, 44) == 0 && BitConverter.ToInt16(pcm, pcm.Length - 2) == 0,
                "PCM");
        }
        if (args.Length == 2 && args[0] == "--web-assets") WebAssets(args[1]);
        if (args.Length == 2 && args[0] == "--screenshots") Screenshots(args[1]);
        Console.WriteLine("ResetCast scenarios passed");
    }

    private static void Licenses()
    {
        using var resource = typeof(Renderer).Assembly.GetManifestResourceStream("Licenses.zip");
        using var archive = new ZipArchive(resource);
        string brand = Path.Combine(FixtureDirectory(), "..", "..", "brand");
        foreach (string name in new[] { "Galmuri-LICENSE.txt", "Fluent-LICENSE.txt" })
        {
            using var input = archive.GetEntry(name).Open();
            using var copy = new MemoryStream();
            input.CopyTo(copy);
            Require(copy.ToArray().SequenceEqual(File.ReadAllBytes(Path.Combine(brand, name))), "license " + name);
        }
    }

    private static void Timing()
    {
        var timing = new HttpTiming();
        var t = new DateTimeOffset(2026, 12, 14, 0, 0, 0, TimeSpan.Zero);
        TimeSpan Observe(int code, string retry = null) =>
            timing.Observe(code, t, t.AddSeconds(2), t.AddSeconds(11).ToString("r"), retry);

        Require(Observe(429, "75").TotalSeconds == 75 && timing.ClockOffset == TimeSpan.FromSeconds(10),
                "Retry-After seconds");
        Require(Observe(429, t.AddSeconds(101).ToString("r")).TotalSeconds == 90, "Retry-After date");
        Require(Observe(429, "invalid").TotalSeconds == 60, "Retry-After fallback");
        foreach (int wait in new[] { 60, 120, 240, 480, 600, 600 })
            Require(Observe(503).TotalSeconds == wait, "5xx");
        Require(Observe(200) == TimeSpan.Zero && Observe(500).TotalSeconds == 60, "backoff reset");
    }

    private static void Font()
    {
        // 비대칭 글자로 좌우 비트 순서와 위아래 행 순서를 함께 검사합니다.
        byte[] expected = { 31, 16, 16, 30, 16, 16, 16 };
        int glyph = PixelFont.Offset('F');
        Require(PixelFont.Rows.Length % expected.Length == 0, "font");
        for (int row = 0; row < expected.Length; row++)
            Require(PixelFont.Rows[glyph + row] == expected[row], "font");
        Require(PixelFont.Offset('f') == glyph && PixelFont.Offset('~') == PixelFont.Offset('?'), "font fallback");
    }

    private static void Json()
    {
        var array = (List<object>)J.Parse(" [false, null, -1.25e+2, \"\\uD83D\\uDCFA\\n\\\"\\\\\\/\"] ");
        Require(array.Count == 4 && array[0] is false && array[1] == null &&
                Equals(array[2], -125d) && Equals(array[3], "📺\n\"\\/"), "JSON");
        Require(J.Get(array, "4") == null && J.Get(array, "0.missing") == null, "JSON path");
        foreach (string bad in new[] { "", "01", "1.", "+1", "1e", "1e9999", "nul", "[1,]", "true false",
                                        "{\"x\":1,\"x\":2}", "{\"x\":}", "\"\\u0g00\"", "\"\\x\"", "\"\n\"",
                                        new string('[', 65) + new string(']', 65) })
        {
            try { J.Parse(bad); }
            catch (FormatException) { continue; }
            throw new InvalidDataException("invalid JSON accepted");
        }
    }
}
