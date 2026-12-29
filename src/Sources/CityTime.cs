using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;

namespace ResetCast.Sources;

internal static class CityTime
{
    // Open-Meteo의 IANA 이름을 Windows 시간대 규칙으로 변환합니다.
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [DllImport("icu.dll", CharSet = CharSet.Unicode, ExactSpelling = true, CallingConvention = CallingConvention.Cdecl)]
    private static extern int ucal_getWindowsTimeZoneID(string id, int length, StringBuilder result,
                                                       int capacity, ref int error);

    internal static TimeZoneInfo Resolve(string id)
    {
        if (string.IsNullOrEmpty(id) || id.Length > 128) return null;
        foreach (char c in id) if (char.IsControl(c)) return null;
        try
        {
            var name = new StringBuilder(128);
            int error = 0;
            int size = ucal_getWindowsTimeZoneID(id, id.Length, name, name.Capacity, ref error);
            return error <= 0 && size > 0 && size < name.Capacity
                ? TimeZoneInfo.FindSystemTimeZoneById(name.ToString()) : null;
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException
                                   or TimeZoneNotFoundException or InvalidTimeZoneException) { return null; }
    }

    internal static DateTimeOffset Convert(DateTimeOffset at, TimeZoneInfo zone) =>
        zone == null ? at.ToLocalTime() : TimeZoneInfo.ConvertTime(at, zone);

    internal static string Label(DateTimeOffset local, TimeZoneInfo zone)
    {
        if ((zone ?? TimeZoneInfo.Local).Id == "Korea Standard Time") return "KST";
        if (local.Offset == TimeSpan.Zero) return "UTC";
        return "UTC" + local.ToString(local.Offset.Minutes == 0 ? "%z" : "zzz", CultureInfo.InvariantCulture);
    }

    internal static string Date(DateTimeOffset local) =>
        local.ToString(Voice.Pick("M월 d일 HH:mm", "MMM d HH:mm"), CultureInfo.InvariantCulture).ToUpperInvariant();
}
