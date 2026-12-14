using static ResetCast.Voice;

namespace ResetCast.Updates;

// 업데이트 창의 픽셀 문구만 둡니다. tools/brand/korean.py가 이 파일의 한글로 화면 글자를 만듭니다.
internal static class Captions
{
    internal static string Title(int phase) => phase switch
    {
        0 => Pick("확인 중...", "CHECKING..."),
        1 => Pick("새 버전", "NEW VERSION"),
        2 => Pick("최신 버전", "UP TO DATE"),
        3 => Pick("업데이트 중...", "UPDATING..."),
        _ => Pick("업데이트 실패", "UPDATE FAILED")
    };

    internal static string Badge => Pick("방송 중", "ON AIR");

    internal static string[] Steps => Ko ? new[] { "받기", "확인", "교체", "재시작" } : new[] { "GET", "CHECK", "SWAP", "RESTART" };
}
