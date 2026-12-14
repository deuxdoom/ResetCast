using System;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace ResetCast.Sources;

internal static class CodexCli
{
    internal static string Find(string configured)
    {
        if (!string.IsNullOrWhiteSpace(configured))
        {
            string path = Environment.ExpandEnvironmentVariables(configured.Trim().Trim('"'));
            if ((path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ||
                 path.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase)) && File.Exists(path))
                return Path.GetFullPath(path);
        }

        string arch = Environment.GetEnvironmentVariable("PROCESSOR_ARCHITEW6432") ??
                      Environment.GetEnvironmentVariable("PROCESSOR_ARCHITECTURE");
        bool arm = string.Equals(arch, "ARM64", StringComparison.OrdinalIgnoreCase);
        string npm = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "npm");
        string native = Path.Combine(npm, @"node_modules\@openai\codex\node_modules\@openai",
            arm ? "codex-win32-arm64" : "codex-win32-x64", "vendor",
            arm ? "aarch64-pc-windows-msvc" : "x86_64-pc-windows-msvc", @"bin\codex.exe");
        if (File.Exists(native)) return native;

        string shim = null;
        foreach (string segment in (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';'))
        {
            string dir = segment.Trim().Trim('"');
            if (dir.Length == 0 || dir.IndexOfAny(Path.GetInvalidPathChars()) >= 0 || !Path.IsPathRooted(dir))
                continue;
            string exe = Path.Combine(dir, "codex.exe");
            if (File.Exists(exe)) return exe;
            if (shim != null) continue;
            string cmd = Path.Combine(dir, "codex.cmd");
            if (File.Exists(cmd)) shim = cmd;
        }
        return shim;
    }

    internal static ProcessStartInfo Command(string path)
    {
        var info = new ProcessStartInfo(path, "app-server")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = Path.GetDirectoryName(path),
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8
        };
        if (path.EndsWith(".cmd", StringComparison.OrdinalIgnoreCase))
        {
            info.FileName = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            info.EnvironmentVariables["RESETCAST_CMD"] = path;
            info.Arguments = "/d /v:off /s /c \"\"%RESETCAST_CMD%\" app-server\"";
        }
        return info;
    }
}
