using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace ResetCast;

internal static class Chime
{
    private static int playing;

    [DllImport("winmm.dll", EntryPoint = "PlaySoundW", ExactSpelling = true)]
    private static extern bool PlaySound(byte[] pcm, IntPtr module, uint flags);

    internal static void Play(bool landed)
    {
        if (Interlocked.Exchange(ref playing, 1) != 0) return;
        ThreadPool.QueueUserWorkItem(_ =>
        {
            // 동기 재생이 끝날 때까지 배열이 고정됩니다. UI 스레드는 기다리지 않습니다.
            const uint memory = 4, noDefault = 2, system = 0x200000;
            try { PlaySound(Render(landed), IntPtr.Zero, memory | noDefault | system); }
            finally { Interlocked.Exchange(ref playing, 0); }
        });
    }

    internal static byte[] Render(bool landed)
    {
        const int rate = 16000;
        int samples = (landed ? 790 : 360) * (rate / 1000);
        byte[] wave = new byte[44 + 2 * samples];
        using var writer = new BinaryWriter(new MemoryStream(wave));
        writer.Write(0x46464952); // RIFF
        writer.Write(wave.Length - 8);
        writer.Write(0x45564157); // WAVE
        writer.Write(0x20746d66); // fmt
        writer.Write(16);
        writer.Write(0x00010001); // PCM, mono
        writer.Write(rate);
        writer.Write(rate * 2);
        writer.Write(0x00100002); // 16 bit
        writer.Write(0x61746164); // data
        writer.Write(2 * samples);

        // 두 음으로 채널을 열고 확정 때만 B♭ 장화음으로 마칩니다.
        // 끝의 네 음은 Fupi의 Win Jingle을 이조·단축했습니다 (CC0).
        // https://opengameart.org/content/win-jingle
        for (int i = 0; i < samples; i++)
        {
            double ms = i * 1000.0 / rate;
            double value = Note(ms, 587.33, 158) + Note(ms - 96, 698.46, 264);
            if (landed)
            {
                value += Note(ms - 248, 466.16, 144) + Note(ms - 322, 587.33, 144)
                    + Note(ms - 396, 698.46, 144) + Note(ms - 470, 932.33, 320)
                    + 0.40 * Note(ms - 248, 233.08, 542);
            }
            writer.Write((short)(value * 7500));
        }
        return wave;
    }

    private static double Note(double ms, double hz, double length)
    {
        if (ms <= 0 || ms >= length) return 0;
        double phase = 0.002 * Math.PI * hz * ms;
        double fade = 1 - ms / length;
        double tone = Math.Sin(phase) + 0.18 * Math.Sin(3 * phase) + 0.07 * Math.Sin(5 * phase);
        return Math.Min(1, ms / 5) * fade * fade * tone;
    }
}
