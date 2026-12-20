using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace grzyClothTool.Helpers;

public static class UpdateHelper
{
    public const string Repository = "https://github.com/liltommy142/3ASClothTool";
    public const string Releases = Repository + "/releases";
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(8) };

    public static string GetCurrentVersion() =>
        typeof(UpdateHelper).Assembly.GetCustomAttribute<AssemblyFileVersionAttribute>().Version;

    public static bool IsNewer(string tag) =>
        Version.TryParse(tag?.TrimStart('v', 'V'), out var version)
        && version > Version.Parse(GetCurrentVersion());

    // Only notify. A release must never overwrite an open project or replace a running app.
    public static async Task<JsonElement?> LatestAsync()
    {
        if (Environment.GetCommandLineArgs().Contains("--skipUpdate")) return null;
        using var request = new HttpRequestMessage(HttpMethod.Get,
            "https://api.github.com/repos/liltommy142/3ASClothTool/releases/latest");
        request.Headers.UserAgent.ParseAdd("3ASClothTool/" + GetCurrentVersion());
        using var response = await Client.SendAsync(request);
        if (response.StatusCode == HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return JsonSerializer.Deserialize<JsonElement>(await response.Content.ReadAsStringAsync());
    }
}
