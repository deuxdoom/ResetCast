using System.Windows.Forms;
using ResetCast.Updates;
using static ResetCast.Voice;

namespace ResetCast.Tv;

internal sealed partial class TvWindow
{
    private readonly Timer updates = new Timer { Interval = 60000 };

    // 시작 1분 뒤와 그 뒤 하루마다 확인합니다. UpdateCheck=false면 메뉴에서 직접 확인할 때만 조회합니다.
    private void WatchUpdates()
    {
        updates.Tick += delegate
        {
            updates.Interval = 86400000;
            UpdateWindow.Check(false, this);
        };
        if (settings?.Config.Enabled("UpdateCheck") ?? true) updates.Start();
    }

    // 교체 후 다시 시작한 새 버전이 화면 아래와 툴팁에 1분 동안 결과를 표시합니다.
    internal void Updated()
    {
        message = Pick("ResetCast를 " + Application.ProductVersion + " 버전으로 업데이트했습니다.",
                       "ResetCast was updated to " + Application.ProductVersion + ".");
        noticeLine = "UPDATED V" + Application.ProductVersion;
        messageUntil = site.Now.AddMinutes(1);
        Render(true);
    }
}
