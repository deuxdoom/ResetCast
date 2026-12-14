using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("ResetCast.Tests")]

namespace ResetCast;

internal static class SelfTest
{
    internal static int Run()
    {
        try
        {
            Fixtures();
            return 0;
        }
        catch (Exception error)
        {
            Console.Error.WriteLine(error is InvalidDataException ? error.Message : error.GetType().Name);
            return 1;
        }
    }

    internal static void Require(bool valid, string test)
    {
        if (!valid) throw new InvalidDataException(test);
    }

    internal static string FixtureDirectory()
    {
        const string relative = @"docs\fixtures";
        if (Directory.Exists(relative)) return Path.GetFullPath(relative);
        for (var dir = new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory); dir != null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, relative);
            if (Directory.Exists(path)) return path;
        }
        throw new InvalidDataException(relative);
    }

    private static void Fixtures()
    {
        string root = FixtureDirectory();
        var tests = (Dictionary<string, object>)J.Parse(File.ReadAllText(Path.Combine(root, "contract.json")));
        Require(tests.Count == 9, "fixture count");
        foreach (var test in tests)
        {
            string name = test.Key + ".json";
            Require(Path.GetFileName(name) == name && name.IndexOf(':') < 0, name);
            object json = J.Parse(File.ReadAllText(Path.Combine(root, name)));
            var fields = (Dictionary<string, object>)test.Value;
            Require(fields.Count > 0, name);
            foreach (var field in fields)
            {
                string key = field.Key;
                bool ok = Equals(J.Get(json, key), field.Value);
                if (field.Value == null)
                {
                    int dot = key.LastIndexOf('.');
                    object parent = dot < 0 ? json : J.Get(json, key.Substring(0, dot));
                    ok &= parent is Dictionary<string, object> map && map.ContainsKey(key.Substring(dot + 1));
                }
                Require(ok, name + " " + key);
            }
        }

        string html = File.ReadAllText(Path.Combine(root, "otr_hero_snippet.html"));
        string Attribute(string name)
        {
            string marker = " " + name + "=\"";
            int at = html.IndexOf(marker, StringComparison.Ordinal);
            Require(at >= 0, name);
            int start = at + marker.Length;
            int end = html.IndexOf('"', start);
            Require(end > start, name);
            return WebUtility.HtmlDecode(html.Substring(start, end - start));
        }
        Require(Attribute("data-last") == "2026-12-12T04:09:55.719Z" &&
                Attribute("data-last-id") == "2131602423676641488" &&
                Equals(J.Get(J.Parse(Attribute("data-s")), "likely"), "Likely."), "otr_hero_snippet");
    }
}
