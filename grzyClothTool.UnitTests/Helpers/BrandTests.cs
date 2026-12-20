using grzyClothTool.Helpers;
using System.Reflection;

namespace grzyClothTool.UnitTests.Helpers;

public class BrandTests
{
    [Fact]
    public void AssemblyIdentityMatchesFork()
    {
        var assembly = typeof(UpdateHelper).Assembly;
        Assert.Equal("3ASClothTool", assembly.GetName().Name);
        Assert.Equal("3AM Studio", assembly.GetCustomAttribute<AssemblyCompanyAttribute>()?.Company);
        Assert.Equal("3ASClothTool", assembly.GetCustomAttribute<AssemblyProductAttribute>()?.Product);
        Assert.Equal("1.4.2", UpdateHelper.GetCurrentVersion());
        Assert.Equal("https://github.com/liltommy142/3ASClothTool/releases", UpdateHelper.Releases);
    }

    [Theory]
    [InlineData("v1.4.2", false)]
    [InlineData("v1.3.0", false)]
    [InlineData("v1.4.3", true)]
    [InlineData("v1.4.3-rc1", false)]
    public void OnlyNewStableTagsTriggerNotification(string tag, bool expected)
        => Assert.Equal(expected, UpdateHelper.IsNewer(tag));
}
