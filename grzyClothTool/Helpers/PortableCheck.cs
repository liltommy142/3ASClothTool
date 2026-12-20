using ImageMagick;
using System;
using System.IO;

namespace grzyClothTool.Helpers;

internal static class PortableCheck
{
    // Run through the published app host so missing native libraries fail the release.
    public static void Run()
    {
        var folder = Directory.CreateTempSubdirectory("3as-test-");
        try
        {
            var png = Path.Combine(folder.FullName, "test.png");
            using var source = new MagickImage(MagickColors.Red, 32, 32);
            source.Write(png);
            using var decoded = ImgHelper.GetImage(png);
            var dds = decoded.ToByteArray(MagickFormat.Dds);
            if (!dds.AsSpan().StartsWith("DDS "u8))
                throw new InvalidDataException("DDS encoding failed.");
            var texture = CodeWalker.Utils.DDSIO.GetTexture(dds);
            if (texture.Width != 32 || texture.Height != 32)
                throw new InvalidDataException("CodeWalker failed to read the texture.");
            if (Properties.Resources.ResourceManager.GetObject("reservedDrawable") is not byte[] { Length: > 0 })
                throw new InvalidDataException("Missing bundled drawable.");
            App.ChangeTheme(true);
        }
        finally { folder.Delete(true); }
    }
}
