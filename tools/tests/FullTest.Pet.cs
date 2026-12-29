using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using ResetCast.Tv;
using static ResetCast.SelfTest;

namespace ResetCast;

internal static partial class FullTest
{
    private static void PetChecks(string path)
    {
        var prior = CultureInfo.CurrentUICulture;
        try
        {
            foreach (string locale in new[] { "ko-KR", "en-US" })
            {
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(locale);
                using var data = new MemoryStream();
                PetPackage.Write(data);
                data.Position = 0;
                using var zip = new ZipArchive(data, ZipArchiveMode.Read);
                Require(zip.Entries.Count == 2, "pet package");
                using var json = new StreamReader(zip.GetEntry("resetcast/pet.json").Open());
                var manifest = J.Parse(json.ReadToEnd());
                Require(Equals(J.Get(manifest, "id"), "resetcast") &&
                        Equals(J.Get(manifest, "displayName"), "ResetCast") &&
                        Equals(J.Get(manifest, "spritesheetPath"), "spritesheet.png"), "pet manifest");
                Require(((string)J.Get(manifest, "description")).Contains(Voice.Ko ? "파란색" : "blue"),
                        "pet language");
                using var sprite = zip.GetEntry("resetcast/spritesheet.png").Open();
                using var png = new MemoryStream();
                sprite.CopyTo(png);
                Require(png.Length <= 20 * 1024 * 1024, "pet size");
                png.Position = 0;
                using var sheet = new Bitmap(png);
                CheckSheet(sheet);
                if (path != null && !Voice.Ko) File.WriteAllBytes(path, png.ToArray());
            }
        }
        finally { CultureInfo.CurrentUICulture = prior; }
        foreach (float scale in new[] { .75f, 1, 1.5f, 2.25f })
        {
            using var tv = new Renderer(scale);
            var frame = new Frame { Mode = Screen.OnAir, Head = "5H LEFT", Big = "42%", Fraction = .42,
                Foot = "NEXT RESET", When = "DEC 30 16:59", Zone = "KST" };
            for (int i = 0; i <= 10; i++)
            {
                tv.DrawPet(frame, 0, 0, reveal: i / 10f);
                var image = tv.Image;
                Require(image.GetPixel(image.Width / 2, image.Height / 2).A == 255, "pet transition continuity");
                if (i == 0 || i == 10)
                    Require(image.GetPixel(image.Width / 10, image.Height / 2).A == (i == 0 ? 255 : 0),
                            "pet transition width");
            }
            for (int row = 0; row < Pet.Counts.Length; row++)
                for (int i = 0; i < Pet.Counts[row]; i++)
                {
                    tv.DrawPet(frame, row, i);
                    var image = tv.Image;
                    Require(image.GetPixel(0, 0).A == 0 && image.GetPixel(image.Width/2, image.Height/2).A == 255,
                            "live pet alpha");
                }
            tv.ReleasePet();
            tv.Draw(frame);
            Require(tv.Image.GetPixel(tv.Image.Width / 2, tv.Image.Height / 2).A == 255, "return to TV");
        }
    }

    private static void CheckSheet(Bitmap sheet)
    {
        int[] counts = { 6, 8, 8, 4, 5, 8, 6, 6, 6 };
        Require(sheet.Width == 1536 && sheet.Height == 1872, "pet dimensions");
        for (int row = 0; row < 9; row++)
            for (int col = 0; col < 8; col++)
            {
                int x = col * 192, y = row * 208;
                bool used = col < counts[row];
                Require(sheet.GetPixel(x+96, y+115).A == (used ? 255 : 0), "pet cell");
                if (used)
                {
                    var shadow = sheet.GetPixel(x+96, y+192);
                    Require(shadow.R == 0 && shadow.G == 0 && shadow.B == 0 && shadow.A is > 0 and < 60, "pet shadow");
                }
                for (int i = 0; i < 208; i++)
                    Require(sheet.GetPixel(x, y+i).A == 0 && sheet.GetPixel(x+191, y+i).A == 0, "pet edge");
                for (int i = 0; i < 192; i++)
                    Require(sheet.GetPixel(x+i, y).A == 0 && sheet.GetPixel(x+i, y+207).A == 0, "pet edge");
            }
    }
}
