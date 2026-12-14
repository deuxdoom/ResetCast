using System;
using System.Drawing.Imaging;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace ResetCast.Tv;

internal static class PetPackage
{
    // ZIP 안의 폴더명과 ID는 OS 언어와 관계없이 같습니다.
    private static string Manifest => "{\n  \"id\": \"resetcast\",\n  \"displayName\": \"ResetCast\",\n" +
        "  \"description\": \"" + Voice.Pick("작업할 때 곁을 지키는 작은 파란색 TV입니다.",
            "A little blue CRT that tunes in while you work.") + "\",\n  \"spritesheetPath\": \"spritesheet.png\"\n}\n";

    internal static void Write(Stream destination)
    {
        using var archive = new ZipArchive(destination, ZipArchiveMode.Create, true);
        using (var entry = archive.CreateEntry("resetcast/pet.json").Open())
        using (var writer = new StreamWriter(entry, new UTF8Encoding(false)))
            writer.Write(Manifest);
        using var png = new MemoryStream();
        using (var sheet = Pet.Sheet()) sheet.Save(png, ImageFormat.Png);
        using var sprite = archive.CreateEntry("resetcast/spritesheet.png", CompressionLevel.Fastest).Open();
        png.WriteTo(sprite);
    }

    internal static void Save(string path)
    {
        string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                Write(output);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
