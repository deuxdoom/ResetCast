using ResetCast.Tv;

namespace ResetCast;

internal static class SelfTest
{
    internal static int Run()
    {
        // 비대칭 글자로 좌우 비트 순서와 위아래 행 순서를 함께 검사합니다.
        byte[] expected = { 31, 16, 16, 30, 16, 16, 16 };
        byte[] glyph = PixelFont.Get('F');
        if (glyph.Length != expected.Length)
            return 1;
        for (int row = 0; row < expected.Length; row++)
            if (glyph[row] != expected[row])
                return 1;

        if (PixelFont.Get('f') != glyph || PixelFont.Get('~') != PixelFont.Get('?'))
            return 1;
        return 0;
    }
}
