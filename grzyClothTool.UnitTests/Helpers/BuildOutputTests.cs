using grzyClothTool.Helpers;

namespace grzyClothTool.UnitTests.Helpers;

public class BuildOutputTests
{
    [Fact]
    public async Task DelayedWriteFinishesBeforeOldOutputIsReplaced()
    {
        using var temp = new TestTempDirectory();
        var target = Directory.CreateDirectory(temp.FilePath("build_output")).FullName;
        var old = Path.Combine(target, "old.ydd");
        File.WriteAllText(old, "old");
        var release = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var build = BuildOutput.PublishAsync(target, async stage =>
        {
            await release.Task;
            await File.WriteAllTextAsync(Path.Combine(stage, "new.ydd"), "new");
        }, Assert.Fail);
        Assert.True(File.Exists(old));
        Assert.False(build.IsCompleted);
        release.SetResult(true);
        await build;
        Assert.False(File.Exists(old));
        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "new.ydd")));
    }

    [Fact]
    public async Task FailedWritePreservesOutputAndCleansPartialFiles()
    {
        using var temp = new TestTempDirectory();
        var target = Directory.CreateDirectory(temp.FilePath("build_output")).FullName;
        var old = Path.Combine(target, "old.ydd");
        File.WriteAllText(old, "old");
        await Assert.ThrowsAsync<IOException>(() => BuildOutput.PublishAsync(target, async stage =>
        {
            await File.WriteAllTextAsync(Path.Combine(stage, "partial.ytd"), "partial");
            throw new IOException("Disk full");
        }, Assert.Fail));
        Assert.Equal("old", File.ReadAllText(old));
        Assert.Single(Directory.GetFileSystemEntries(temp.Path));
    }

    [Fact]
    public async Task EmptyBuildCannotReplaceOutput()
    {
        using var temp = new TestTempDirectory();
        var target = Directory.CreateDirectory(temp.FilePath("build_output")).FullName;
        File.WriteAllText(Path.Combine(target, "old"), "old");
        await Assert.ThrowsAsync<InvalidDataException>(() =>
            BuildOutput.PublishAsync(target, _ => Task.CompletedTask, Assert.Fail));
        Assert.True(File.Exists(Path.Combine(target, "old")));
    }

    [Fact]
    public async Task CustomFolderKeepsUnrelatedFiles()
    {
        using var temp = new TestTempDirectory();
        var custom = Directory.CreateDirectory(temp.FilePath("my_build_output")).FullName;
        var unrelated = Path.Combine(custom, "keep.txt");
        File.WriteAllText(unrelated, "keep");
        await BuildOutput.PublishAsync(custom,
            stage => File.WriteAllTextAsync(Path.Combine(stage, "new"), "ok"), Assert.Fail);
        Assert.True(File.Exists(Path.Combine(custom, "build_output", "new")));
        Assert.True(File.Exists(unrelated));
    }
}
