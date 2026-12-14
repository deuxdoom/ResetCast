using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace ResetCast.Sources;

// 작업 핸들이 닫히면 이 호출이 시작한 cmd → node → codex 자식 트리까지 정리합니다.
internal static class ChildJob
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Limits
    {
        public long ProcessTime, JobTime;
        public uint Flags;
        public UIntPtr MinWorkingSet, MaxWorkingSet;
        public uint ProcessCount;
        public UIntPtr Affinity;
        public uint Priority, Scheduling;
        public ulong Reads, Writes, Other, ReadBytes, WrittenBytes, OtherBytes;
        public UIntPtr ProcessMemory, JobMemory, PeakProcess, PeakJob;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern SafeFileHandle CreateJobObjectW(IntPtr attributes, IntPtr name);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetInformationJobObject(SafeFileHandle job, int info, ref Limits limits, int size);
    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AssignProcessToJobObject(SafeFileHandle job, IntPtr process);

    internal static SafeFileHandle Start(Process child)
    {
        const uint killOnClose = 0x2000, priorityClass = 0x20;
        const int extendedLimits = 9;
        // 위젯이 직접 실행한 CLI와 그 자식만 입력을 처리하는 앱보다 낮은 우선순위로 실행합니다.
        var limits = new Limits { Flags = killOnClose | priorityClass, Priority = (uint)ProcessPriorityClass.BelowNormal };
        var job = CreateJobObjectW(IntPtr.Zero, IntPtr.Zero);
        try
        {
            if (job.IsInvalid || !SetInformationJobObject(job, extendedLimits, ref limits, Marshal.SizeOf(limits)))
                throw new Win32Exception();
            child.Start();
            if (!AssignProcessToJobObject(job, child.Handle))
            {
                var error = new Win32Exception();
                if (!child.HasExited) child.Kill();
                throw error;
            }
            return job;
        }
        catch
        {
            job.Dispose();
            throw;
        }
    }
}
