using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace grzyClothTool.Helpers;

public static class BuildOutput
{
    public static string Destination(string selected)
    {
        var path = Path.TrimEndingDirectorySeparator(Path.GetFullPath(selected));
        return string.Equals(Path.GetFileName(path), "build_output", StringComparison.OrdinalIgnoreCase)
            ? path : Path.Combine(path, "build_output");
    }

    public static async Task PublishAsync(string selected, Func<string, Task> build, Action<string> warn)
    {
        var target = Destination(selected);
        var parent = Path.GetDirectoryName(target)!;
        var id = Guid.NewGuid().ToString("N");
        var work = Path.Combine(parent, ".build-" + id);
        var staged = Path.Combine(work, "output");
        var previous = Path.Combine(parent, ".previous-" + id);
        try
        {
            Directory.CreateDirectory(staged);
            await build(staged);
            if (!Directory.EnumerateFiles(staged, "*", SearchOption.AllDirectories).Any())
                throw new InvalidDataException("Build produced no files.");

            bool replace = Directory.Exists(target);
            if (replace)
            {
                if ((File.GetAttributes(target) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Cannot replace a linked output folder.");
                Directory.Move(target, previous);
            }
            try
            {
                Directory.Move(staged, target);
            }
            catch (Exception publishError) when (replace)
            {
                try { Directory.Move(previous, target); }
                catch (Exception rollbackError)
                {
                    throw new IOException($"Previous output preserved at {previous}",
                        new AggregateException(publishError, rollbackError));
                }
                throw;
            }
            if (replace) Cleanup(previous, warn);
        }
        finally { Cleanup(work, warn); }
    }

    public static void Cleanup(string path, Action<string> warn)
    {
        try
        {
            if (Directory.Exists(path)) Directory.Delete(path, true);
        }
        catch (Exception ex) { warn($"Could not clean up {path}: {ex.Message}"); }
    }
}
