#if EXTRAS
using System;
using ResetCast.Sources;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    // 계정 파일을 읽거나 네트워크로 보내지 않고 파서와 허용 경계만 검증합니다.
    private static void Extras()
    {
        var raw = J.Parse("{\"rate_limit\":{\"primary_window\":{\"limit_window_seconds\":604800," +
            "\"used_percent\":33,\"reset_at\":1797700000},\"secondary_window\":{\"limit_window_seconds\":18000," +
            "\"used_percent\":99,\"reset_at\":1797220000}}}");
        var state = Wham.Parse(raw);
        Require(state.ViaWham && state.Weekly?.UsedPercent == 33 && state.FiveHour?.UsedPercent == 99, "wham");
        Wham.Credits(state, J.Parse("{\"available_count\":2,\"credits\":[{\"id\":\"fake\"," +
            "\"expires_at\":1797220000,\"status\":\"available\"}]}"));
        Require(state.AvailableCount == 2 && state.Credits[0].ExpiresAt?.ToUnixTimeSeconds() == 1797220000 &&
                Wham.Parse(J.Parse("{}")) == null, "wham credits");
        Require(Phone.Valid("sample_AB-93") && !Phone.Valid(null) && !Phone.Valid("one/two") &&
                !Phone.Valid("foo?topic=x") && !Phone.Valid("a\r\nX"), "ntfy topic");
        using var h = new Http("https://example.invalid/");
        bool denied = false;
        try { h.Get("/backend-api/wham/usage", "invalid"); }
        catch (ArgumentException) { denied = true; }
        Require(denied, "fixed destination");
    }
}
#endif
