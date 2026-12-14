using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using ResetCast.Sources;
using ResetCast.Tv;

namespace ResetCast;

internal static partial class FullTest
{
    // 웹 체험도 같은 렌더러와 음원을 사용합니다. 배포 exe에는 이 코드가 들어가지 않습니다.
    private static void WebAssets(string folder)
    {
        Directory.CreateDirectory(folder);
        string Target(string file) => Path.Combine(folder, file);
        using var tv = new Renderer(2);
        tv.Draw(new Frame { Mode = Screen.Clock });
        tv.Image.Save(Target("cabinet.png"), ImageFormat.Png);
        using var sky = new Bitmap(4 * 56, 48);
        using (var g = Graphics.FromImage(sky))
        {
            Sky[] icons = { Sky.Sun, Sky.Cloud, Sky.Rain, Sky.Snow };
            for (int i = 0; i < icons.Length; i++)
            {
                tv.Draw(new Frame { Mode = Screen.Clock, Sky = icons[i], Foot = "" });
                g.DrawImage(tv.Image, new Rectangle(i * 56, 0, 56, 48), 76, 194, 56, 48, GraphicsUnit.Pixel);
            }
        }
        sky.Save(Target("weather.png"), ImageFormat.Png);
        using var pet = Pet.Sheet();
        pet.Save(Target("pet.png"), ImageFormat.Png);
        File.WriteAllBytes(Target("watch.wav"), Chime.Render(false));
        File.WriteAllBytes(Target("landed.wav"), Chime.Render(true));
    }
}
