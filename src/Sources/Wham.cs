#if EXTRAS
using System;
using System.Collections.Generic;
using System.IO;

namespace ResetCast.Sources;

// 확장판에서 명시적으로 켠 경우에만 사용합니다. 읽기 실패 시 로그인이나 토큰 갱신을 시도하지 않습니다.
internal sealed class Wham : IDisposable
{
    private readonly Http http = new Http("https://chatgpt.com/");

    internal PersonalState Read()
    {
        try
        {
            if (http.RetryAfter > TimeSpan.Zero) return null;
            string home = Environment.GetEnvironmentVariable("CODEX_HOME");
            if (string.IsNullOrEmpty(home))
                home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".codex");
            if (!Path.IsPathRooted(home) || home.StartsWith(@"\\", StringComparison.Ordinal)) return null;
            var file = new FileInfo(Path.Combine(home, "auth.json"));
            if (!file.Exists || file.Length > 1024*1024) return null;
            var token = J.Get(J.Parse(File.ReadAllText(file.FullName)), "tokens.access_token") as string;
            if (string.IsNullOrWhiteSpace(token) || token.Contains("\r") || token.Contains("\n")) return null;
            var json = http.Get("/backend-api/wham/usage", token);
            if (json == null) return null;
            var state = Parse(J.Parse(json));
            if (state == null) return null;
            string credits = http.Get("/backend-api/wham/rate-limit-reset-credits", token);
            if (credits != null)
            {
                try { Credits(state, J.Parse(credits)); }
                catch (FormatException) { } // 상세 응답이 바뀌어도 한도 응답은 보존합니다.
            }
            return state;
        }
        catch (Exception e) when (e is FormatException or IOException or ArgumentException or
                                  UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException)
        {
            return null;
        }
    }

    internal static PersonalState Parse(object body)
    {
        var state = new PersonalState { ViaWham = true };
        void Add(object row)
        {
            if (!(J.Get(row, "limit_window_seconds") is double seconds) || seconds is not (18000 or 604800))
                return;
            var w = new Window
            {
                UsedPercent = RateLimits.Integer(J.Get(row, "used_percent"), 100),
                ResetsAt = RateLimits.Unix(J.Get(row, "reset_at"))
            };
            if (seconds == 18000 && state.FiveHour == null) state.FiveHour = w;
            else if (seconds == 604800 && state.Weekly == null) state.Weekly = w;
            else throw new FormatException();
        }
        Add(J.Get(body, "rate_limit.primary_window"));
        Add(J.Get(body, "rate_limit.secondary_window"));
        return state.FiveHour != null || state.Weekly != null ? state : null;
    }

    internal static void Credits(PersonalState state, object body)
    {
        var n = J.Get(body, "available_count");
        if (n == null) return;
        state.AvailableCount = RateLimits.Integer(n, int.MaxValue);
        if (!(J.Get(body, "credits") is List<object> rows)) return;
        var list = new List<Credit>();
        foreach (var row in rows)
            list.Add(new Credit
            {
                Id = J.Get(row, "id") as string,
                Status = J.Get(row, "status") as string,
                ExpiresAt = RateLimits.Unix(J.Get(row, "expires_at")),
                GrantedAt = RateLimits.Unix(J.Get(row, "granted_at"))
            });
        state.Credits = list.ToArray();
    }

    public void Dispose() => http.Dispose();
}
#endif
