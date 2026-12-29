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

    private void PetFrame(long ms, ref double delay)
    {
        bool wave = ms - waveAt < 640;
        if (!wave && cycle.Act != 0)
        {
            int age = cycle.Age;
            int pose = cycle.Act switch
            {
                1 => age < 650 || age >= 1950 ? 1 : 2,
                2 => 8, 3 => 4, _ => 3
            };
            int index = (age / (pose == 4 ? 130 : pose == 8 ? 200 : 100)) % Pet.Counts[pose];
            float step = cycle.Act == 1 ? (float)Math.Sin(age * Math.PI / 1300) * 20 : 0;
            renderer.DrawPet(frame, pose, index, step);
            return;
        }

        long tick = wave ? ms - waveAt : (ms - petAt) % 60000;
        bool moving = wave || cycle.Play && tick < 960;
        if (moving) delay = Math.Min(delay, 160 - tick % 160);
        else if (cycle.Play) delay = Math.Min(delay, 60000 - tick);
        renderer.DrawPet(frame, wave ? 3 : 0, moving ? (int)(tick / 160) : 0);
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

    internal void DrawPet(Frame frame, int row, int index, float step = 0, float reveal = 1)
    {
        petBody ??= new Renderer(1);
        var state = g.Save();
        g.ResetTransform();
        g.Clear(Color.Transparent);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TranslateTransform((28 + step) * scale, 0);
        g.ScaleTransform(.96f * scale, .96f * scale);
        // 실제 경과율과 세 LED는 그대로 두고 문자 영역만 표정으로 바꿉니다.
        if (reveal >= Pet.FaceAt) frame.Head = frame.Big = frame.Foot = frame.When = frame.Zone = null;
        frame.Hover = false;
        Pet.Draw(g, petBody, row, index, frame, reveal);
        g.Restore(state);
        g.Flush();
    }

    internal void ReleasePet()
    {
        petBody?.Dispose();
        petBody = null;
    }
}
