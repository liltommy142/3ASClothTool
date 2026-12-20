using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;

namespace grzyClothTool.Helpers;

// Only fingerprints survive a successful build. The old output is the data store.
public sealed class TextureBuildCache
{
    public sealed record Recipe(string Name, string Extension, bool Optimize,
        int? Width, int? Height, string Compression, int? MipMaps);
    private sealed record Entry(Recipe Settings, string SourceHash, string OutputHash);
    private readonly ConcurrentDictionary<string, Entry> entries = new(StringComparer.OrdinalIgnoreCase);
    private IReadOnlyDictionary<string, Entry> previous;
    private readonly string output;
    private int reused;
    public void Finish() => previous = null;
    public int Reused => reused;
    public int Converted => entries.Count - reused;

    public TextureBuildCache(string output, TextureBuildCache last = null)
    {
        this.output = output;
        if (last != null && StringComparer.OrdinalIgnoreCase.Equals(output, last.output))
            previous = last.entries;
    }

    public async Task WriteAsync(string source, string relative, string destination, Recipe recipe,
        Func<Task<byte[]>> convert)
    {
        // Keep the source stable while the image library reopens it for decoding.
        await using var input = File.OpenRead(source);
        var hash = Convert.ToHexString(await SHA256.HashDataAsync(input));
        if (previous != null && previous.TryGetValue(relative, out var prior)
            && prior.Settings == recipe && prior.SourceHash == hash)
        {
            await using var old = await OpenVerifiedAsync(Path.Combine(output, relative), prior.OutputHash);
            if (old != null)
            {
                await using var target = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                await old.CopyToAsync(target);
                entries[relative] = prior;
                Interlocked.Increment(ref reused);
                return;
            }
        }

        var bytes = await convert();
        if (bytes.Length == 0) throw new InvalidDataException($"Empty texture: {relative}");
        await using var file = new FileStream(destination, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await file.WriteAsync(bytes);
        entries[relative] = new Entry(recipe, hash, Convert.ToHexString(SHA256.HashData(bytes)));
    }

    private static async Task<FileStream> OpenVerifiedAsync(string path, string expected)
    {
        FileStream stream = null;
        try
        {
            stream = File.OpenRead(path);
            if (Convert.ToHexString(await SHA256.HashDataAsync(stream)) == expected)
            {
                stream.Position = 0;
                return stream;
            }
        }
        catch (IOException) { /* Missing or busy output: regenerate. */ }
        catch (UnauthorizedAccessException) { /* No read access: regenerate. */ }
        stream?.Dispose();
        return null;
    }
}
