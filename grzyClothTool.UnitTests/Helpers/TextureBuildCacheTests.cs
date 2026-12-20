using grzyClothTool.Helpers;
using ImageMagick;

namespace grzyClothTool.UnitTests.Helpers;

public class TextureBuildCacheTests
{
    [Fact]
    public void NativeImageLibraryDecodesPngAndWritesDds()
    {
        using var temp = new TestTempDirectory();
        var path = temp.FilePath("source.png");
        using var source = new MagickImage(MagickColors.Red, 32, 32);
        source.Write(path);
        using var decoded = ImgHelper.GetImage(path);
        var dds = decoded.ToByteArray(MagickFormat.Dds);
        Assert.True(dds.AsSpan().StartsWith("DDS "u8));
    }

    [Theory]
    [InlineData("same", 1)]
    [InlineData("input", 0)]
    [InlineData("settings", 0)]
    [InlineData("rename", 0)]
    [InlineData("missing", 0)]
    [InlineData("damaged", 0)]
    public async Task ReusesOnlyMatchingVerifiedTexture(string change, int expected)
    {
        using var temp = new TestTempDirectory();
        var source = temp.FilePath("t.png");
        var old = temp.FilePath("t.ytd");
        var next = temp.FilePath("new.ytd");
        File.WriteAllText(source, "pixels");
        var recipe = new TextureBuildCache.Recipe("test", ".png", true, 64, 64, "DXT5", 5);
        var first = new TextureBuildCache(temp.Path);
        await first.WriteAsync(source, "t.ytd", old, recipe, () => Task.FromResult("original"u8.ToArray()));
        switch (change)
        {
            case "input":
                var time = File.GetLastWriteTimeUtc(source);
                File.WriteAllText(source, "edited");
                File.SetLastWriteTimeUtc(source, time);
                break;
            case "settings": recipe = recipe with { Width = 128 }; break;
            case "rename": recipe = recipe with { Name = "another" }; break;
            case "missing": File.Delete(old); break;
            case "damaged": File.WriteAllText(old, "tampered"); break;
        }
        var second = new TextureBuildCache(temp.Path, first);
        await second.WriteAsync(source, "t.ytd", next, recipe, () => Task.FromResult("converted"u8.ToArray()));
        Assert.Equal(expected, second.Reused);
        Assert.Equal(1 - expected, second.Converted);
        Assert.Equal(expected == 1 ? "original" : "converted", File.ReadAllText(next));
    }
}
