using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using static ResetCast.Voice;

namespace ResetCast.Tv;

internal sealed partial class TvWindow
{
    private bool petMode, showingPet;
    private long petAt, waveAt = -1000;

    // 알림이나 오류가 있거나 사용자가 채널을 선택했다면 정보 화면을 우선합니다.
    private bool PetFrame(long ms, ref double delay)
    {
        if (!petMode || page != 0 || frame.Mode != Screen.OnAir || frame.Badge != null ||
            message != null || noticeLine != null || brain.ShortUnknown || brain.WeekUnknown)
        {
            showingPet = false;
            return false;
        }
        if (!showingPet) petAt = ms;
        showingPet = true;

        // 1분마다 한 번 눈을 깜박이고, 마우스가 들어올 때만 인사합니다.
        int row = ms - waveAt < 640 ? 3 : 0;
        long age = row == 3 ? ms - waveAt : (ms - petAt) % 60000;
        bool moving = age < Pet.Counts[row] * 160;
        delay = Math.Min(delay, moving ? 160 - age % 160 : 60000 - age);
        renderer.DrawPet(frame, row, moving ? (int)(age / 160) : 0);
        return true;
    }

    private void ExportPet()
    {
        using var picker = new SaveFileDialog
        {
            Title = Pick("펫 패키지 저장", "Save pet package"),
            Filter = "ZIP (*.zip)|*.zip",
            FileName = "ResetCast-Pet.zip",
            RestoreDirectory = true
        };
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            if (!string.Equals(Path.GetExtension(picker.FileName), ".zip", StringComparison.OrdinalIgnoreCase))
                throw new IOException();
            PetPackage.Save(picker.FileName);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ExternalException
                                    or System.Security.SecurityException or ArgumentException or NotSupportedException)
        {
            MessageBox.Show(this, Pick("펫 ZIP을 저장할 수 없습니다. 저장 위치와 확장자를 확인하세요.",
                "Could not save the pet ZIP. Check the destination and file extension."), Text);
        }
    }
}

internal sealed partial class Renderer
{
    private Renderer petBody;

    internal void DrawPet(Frame frame, int row, int index)
    {
        petBody ??= new Renderer(1);
        var state = g.Save();
        g.ResetTransform();
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TranslateTransform(28 * scale, 0);
        g.ScaleTransform(.96f * scale, .96f * scale);
        // 실제 경과율과 세 LED는 그대로 두고 문자 영역만 표정으로 바꿉니다.
        frame.Head = frame.Big = frame.Foot = null;
        frame.Hover = false;
        Pet.Draw(g, petBody, row, index, frame);
        g.Restore(state);
        g.Flush();
    }

    internal void ReleasePet()
    {
        petBody?.Dispose();
        petBody = null;
    }
}
