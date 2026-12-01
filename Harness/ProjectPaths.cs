using System.Reflection;

namespace Aoc.Harness;

internal static class ProjectPaths
{
    public static string ProjectDir { get; } = Resolve();

    public static string InputDir => Path.Combine(ProjectDir, "Inputs");

    public static string Input(string fileName) => Path.Combine(InputDir, fileName);

    private static string Resolve()
    {
        // Baked in at build time by build/Aoc.Harness.targets.
        var baked = Assembly.GetEntryAssembly()?
            .GetCustomAttributes<AssemblyMetadataAttribute>()
            .FirstOrDefault(a => a.Key == "AocProjectDir")?.Value;
        if (!string.IsNullOrEmpty(baked) && Directory.Exists(baked))
            return baked;

        // Fallback: nearest folder above the binary that holds a .csproj.
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            if (dir.EnumerateFiles("*.csproj").Any())
                return dir.FullName;

        return Directory.GetCurrentDirectory();
    }
}
