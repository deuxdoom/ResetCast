using System;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Windows.Forms;

namespace ResetCast.Updates;

internal sealed partial class Release
{
    internal const string Signal = @"Local\ResetCast.Updated.";

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool MoveFileEx(string source, string target, int flags);

    private bool Matches(Stream file)
    {
        if (file.Length != Size) return false;
        using var sha = SHA256.Create();
        return string.Equals(BitConverter.ToString(sha.ComputeHash(file)).Replace("-", ""), Hash,
                             StringComparison.OrdinalIgnoreCase);
    }

    internal bool Check(string path)
    {
        using var file = File.OpenRead(path);
        if (!Matches(file)) return false;
        var info = FileVersionInfo.GetVersionInfo(path);
        return info.ProductName == "ResetCast" && info.ProductVersion == Version;
    }

    internal static void Replace(string exe, string fresh)
    {
        // 지난 복구 실패로 남은 백업을 덮어쓰지 않습니다.
        if (File.Exists(exe + ".old")) throw new IOException();
        try { File.Replace(fresh, exe, exe + ".old"); }
        catch
        {
            if (!File.Exists(exe) && File.Exists(exe + ".old")) Restore(exe);
            throw;
        }
    }

    // 기존 실행 파일이 아직 사용 중이므로 복구할 때는 삭제 없이 이름을 되돌립니다.
    internal static bool Restore(string exe)
    {
        const int replaceExisting = 1, writeThrough = 8;
        for (int i = 0; i < 50; i++)
        {
            if (MoveFileEx(exe + ".old", exe, replaceExisting | writeThrough)) return true;
            Thread.Sleep(100);
        }
        return false;
    }

    internal bool Restart(string exe, string fresh, Action<int> step)
    {
        int pid;
        using (var self = Process.GetCurrentProcess()) pid = self.Id;
        using var ready = new EventWaitHandle(false, EventResetMode.ManualReset, Signal + pid, out bool created);
        if (!created) return false;
        Replace(exe, fresh);
        bool started = false;
        Process child = null;
        try
        {
            step(3);
            // 교체된 경로의 실제 바이트를 재검사하고 시작할 때까지 쓰기와 삭제를 막습니다.
            using (var file = File.OpenRead(exe))
            {
                if (!Matches(file)) return false;
                child = Process.Start(exe, "--updated " + pid);
            }
            for (int i = 0; i < 300 && !child.HasExited; i++)
                if (ready.WaitOne(100)) return started = true;
            if (!child.HasExited) child.Kill();
            child.WaitForExit(5000);
        }
        finally
        {
            child?.Dispose();
            if (!started && !Restore(exe)) step(4);
        }
        return false;
    }

    // 새 위젯을 그린 뒤 이전 프로세스가 물러난 경우에만 백업을 지웁니다.
    internal static bool Arrive(int pid, EventWaitHandle ready)
    {
        using (ready)
        try
        {
            using var old = Process.GetProcessById(pid);
            ready.Set();
            if (!old.WaitForExit(30000)) return false;
        }
        catch (Exception error) when (error is ArgumentException or Win32Exception or InvalidOperationException)
        {
            return false;
        }

        try { File.Delete(Application.ExecutablePath + ".old"); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
        return true;
    }
}
