using System;
using System.Globalization;
using System.Net;

namespace ResetCast.Sources;

// 공개 발표 시각은 교차 확인용입니다. 확정이나 사용 가능 판정에는 전달하지 않습니다.
internal static class Fallbacks
{
    internal static string Attribute(string tag, string name)
    {
        string marker = " " + name + "=\"";
        int at = tag.IndexOf(marker, StringComparison.Ordinal);
        if (at < 0) return null;
        int start = at + marker.Length;
        int end = tag.IndexOf('"', start);
        return end > start ? WebUtility.HtmlDecode(tag.Substring(start, end - start)) : null;
    }

    internal static string Announcement(string html, DateTimeOffset now)
    {
        if (html == null) return null;
        int start = html.IndexOf("<section class=\"cx-hero\"", StringComparison.Ordinal);
        if (start < 0) return null;
        int end = html.IndexOf('>', start);
        if (end < 0) return null;
        string tag = html.Substring(start, end - start);
        string stamp = Attribute(tag, "data-last");
        if (stamp == null || !stamp.EndsWith("Z", StringComparison.Ordinal) ||
            !ulong.TryParse(Attribute(tag, "data-last-id"), out _) ||
            !DateTimeOffset.TryParse(stamp, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal, out var at)
            || at > now) return null;
        return at.ToLocalTime().ToString("MM/dd HH:mm", CultureInfo.InvariantCulture);
    }
}
