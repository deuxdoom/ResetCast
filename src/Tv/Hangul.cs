#if EXTRAS
namespace ResetCast.Tv;

internal sealed partial class Renderer
{
    internal bool Korean { get; set; }

    internal static string Header(string head) => head switch
    {
        "ON AIR" => "방송 중",
        "LOADING." => "시간 경과.",
        "LOADING.." => "시간 경과..",
        "LOADING..." => "시간 경과...",
        "FORECAST 24H" => "24시간 예보",
        "! RESET WATCH" => "리셋 예고",
        "RESET LANDED!" => "리셋 확정!",
        "5H REFILLED" => "5시간 충전",
        "WEEKLY REFILL" => "주간 충전",
        "5H LEFT" => "5시간 잔여",
        "WEEKLY LEFT" => "주간 잔여",
        "NO SIGNAL" => "신호 없음",
        _ => null
    };

    private void Hangul(string value, float y, int color, bool glow)
    {
        int start = 121;
        foreach (char c in value) start -= c > 127 ? 10 : 6;
        for (int offset = glow ? 1 : 0; offset >= 0; offset--)
        {
            Brush(color, offset == 1 ? 77 : 255);
            int x = start + offset;
            foreach (char c in value)
            {
                int index = ScreenGlyphs.Characters.IndexOf(c);
                bool ko = index >= 0;
                var latin = ko ? null : PixelFont.Get(c);
                int width = ko ? 9 : 5;
                for (int row = 0; row < (ko ? 9 : 7); row++)
                {
                    int bits = ko ? ScreenGlyphs.Rows[index * 9 + row] : latin[row];
                    for (int col = 0; col < width; col++)
                        if ((bits & (1 << (width - 1 - col))) != 0)
                            g.FillRectangle(fill, x + col*2, y + (ko ? 0 : 2) + row*2 + offset, 2, 2);
                }
                x += (width + 1) * 2;
            }
        }
    }
}
#endif
