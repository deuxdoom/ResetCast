using System;
using System.Drawing;
using System.Windows.Forms;
using ResetCast.Sources;

namespace ResetCast;

// TV 화면을 연결하기 전까지 실제 보고된 개인 한도만 표시합니다.
internal sealed class PersonalView : Form
{
    private readonly PersonalSource source;
    private readonly Label summary = new Label
    {
        Dock = DockStyle.Fill,
        TextAlign = ContentAlignment.MiddleCenter,
        Text = "Codex 한도 확인 중…"
    };

    internal PersonalView(PersonalSource source)
    {
        this.source = source;
        Text = "ResetCast";
        ClientSize = new Size(240, 200);
        KeyPreview = true;
        var refresh = new Button { Dock = DockStyle.Bottom, Height = 32, Text = "개인 한도 새로고침 (F5)" };
        refresh.Click += delegate { source.Refresh(); };
        Controls.Add(summary);
        Controls.Add(refresh);
        source.Updated += UpdateSummary;
    }

    private static string Describe(string name, Window window)
    {
        if (window == null) return "";
        string reset = window.ResetsAt?.ToLocalTime().ToString("MM/dd HH:mm");
        return name + "   " + window.UsedPercent + "% 사용" +
               (reset == null ? "" : "\n리셋 예정  " + reset) + "\n\n";
    }

    private void UpdateSummary(PersonalStatus status, PersonalState state)
    {
        if (!IsHandleCreated || IsDisposed) return;
        string text = status switch
        {
            PersonalStatus.NeedCli => "Codex CLI 필요",
            PersonalStatus.Failed => "개인 한도 조회 실패",
            _ => Describe("5시간", state.FiveHour) + Describe("주간", state.Weekly) +
                 (state.AvailableCount is int count ? "리셋 크레딧  " + count + "개" : "")
        };
        try
        {
            BeginInvoke((Action)(() => summary.Text = text.Length == 0 ? "보고된 한도 없음" : text.TrimEnd()));
        }
        catch (InvalidOperationException) { } // 조회 중 창이 닫혔습니다.
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.F5)
        {
            source.Refresh();
            e.SuppressKeyPress = true;
        }
        base.OnKeyDown(e);
    }

    protected override void WndProc(ref Message message)
    {
        const int powerBroadcast = 0x218, resumeAutomatic = 0x12;
        if (message.Msg == powerBroadcast && message.WParam == (IntPtr)resumeAutomatic)
            source.Refresh();
        base.WndProc(ref message);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) source.Updated -= UpdateSummary;
        base.Dispose(disposing);
    }
}
