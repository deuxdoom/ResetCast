namespace ResetCast.Tv;

internal sealed partial class Renderer
{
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

    private void Hangul(string value, float y, float cell, int color, bool glow)
    {
        int widthSum = -1;
        foreach (char c in value) widthSum += c > 127 && c != '°' ? 10 : 6;
        float original = cell;
        if (widthSum * cell > 172) cell = System.Math.Max(1, 172 / widthSum);
        float start = (float)System.Math.Round(120 - widthSum * cell / 2);
        y += (7*original - 9*cell) / 2;
        for (int offset = glow ? 1 : 0; offset >= 0; offset--)
        {
            Brush(color, offset == 1 ? 77 : 255);
            float x = start + offset;
            foreach (char c in value)
            {
                int index = ScreenGlyphs.Characters.IndexOf(c);
                bool ko = index >= 0;
                var latin = ko ? 0 : PixelFont.Offset(c);
                int width = ko ? 9 : 5;
                for (int row = 0; row < (ko ? 9 : 7); row++)
                {
                    int bits = ko ? ScreenGlyphs.Rows[index * 9 + row] : PixelFont.Rows[latin + row];
                    for (int col = 0; col < width; col++)
                        if ((bits & (1 << (width - 1 - col))) != 0)
                            g.FillRectangle(fill, x + col*cell, y + (ko ? 0 : cell) + row*cell + offset, cell, cell);
                }
                x += (width + 1) * cell;
            }
        }
    }
}
