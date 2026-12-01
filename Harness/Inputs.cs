namespace Aoc.Harness;

internal static class Inputs
{
    public static string RealFile(int day) => ProjectPaths.Input($"day{day}.txt");

    public static string TestFile(int day, string suffix = "") => ProjectPaths.Input($"day{day}_test{suffix}.txt");

    /// <summary>Cached real input; downloaded (and cached) on first use. Only a successful download is cached.</summary>
    public static async Task<string> GetRealAsync(AocClient client, int day, CancellationToken ct)
    {
        var path = RealFile(day);
        if (!File.Exists(path) || new FileInfo(path).Length == 0)
        {
            var downloaded = await client.FetchInputAsync(day, ct);
            Directory.CreateDirectory(ProjectPaths.InputDir);
            await File.WriteAllTextAsync(path, downloaded, ct);
        }
        return Normalize(await File.ReadAllTextAsync(path, ct));
    }

    /// <summary>Example input from a file. Missing file is created empty so you can paste into it; returns null then.</summary>
    public static string? GetTest(int day, string suffix)
    {
        var path = TestFile(day, suffix);
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(ProjectPaths.InputDir);
            File.WriteAllText(path, "");
        }
        var text = Normalize(File.ReadAllText(path));
        return text.Length == 0 ? null : text;
    }

    /// <summary>
    /// Drop \r and trailing newlines only. Leading/trailing spaces on lines are kept on purpose:
    /// column-aligned puzzles (e.g. 2025 day 6) need them, so no full Trim().
    /// </summary>
    public static string Normalize(string s) => s.Replace("\r", "").TrimEnd('\n');
}
