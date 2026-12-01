namespace Aoc.Harness;

/// <summary>
/// The adventofcode.com "session" cookie. Looked up in order:
/// 1. env var AOC_SESSION
/// 2. cookie.txt in the project folder (per-year override, gitignored)
/// 3. %APPDATA%\aoc\session.txt (shared by every year; written when you paste it at the prompt)
/// Accepts the raw value or "session=..." - both work.
/// </summary>
internal static class Session
{
    private static string UserFile =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "aoc", "session.txt");

    private static string ProjectFile => Path.Combine(ProjectPaths.ProjectDir, "cookie.txt");

    private static string? _value;
    private static string? _source; // file it came from; null = env var or prompt

    public static string Get()
    {
        if (_value != null) return _value;

        var env = Normalize(Environment.GetEnvironmentVariable("AOC_SESSION"));
        if (env.Length > 0) return _value = env;

        foreach (var file in new[] { ProjectFile, UserFile })
        {
            if (!File.Exists(file)) continue;
            var value = Normalize(File.ReadAllText(file));
            if (value.Length == 0) continue;
            _source = file;
            return _value = value;
        }

        return Prompt(UserFile);
    }

    /// <summary>Called after AoC rejected the cookie: ask for a new one and overwrite where the old one came from.</summary>
    public static string Replace(string reason)
    {
        Console.WriteLine(reason);
        if (_source == null && Environment.GetEnvironmentVariable("AOC_SESSION") is { Length: > 0 })
            throw new AocException("The AOC_SESSION environment variable holds an invalid cookie. Update it and run again.");
        return Prompt(_source ?? UserFile);
    }

    private static string Prompt(string saveTo)
    {
        if (Console.IsInputRedirected)
            throw new AocException($"No valid session cookie. Put it in {UserFile} or the AOC_SESSION env var.");

        Console.WriteLine("Log in to adventofcode.com, open DevTools > Application > Cookies and copy the 'session' value.");
        Console.Write("session cookie: ");
        var value = Normalize(Console.ReadLine());
        if (value.Length == 0)
            throw new AocException("No session cookie provided.");

        Directory.CreateDirectory(Path.GetDirectoryName(saveTo)!);
        File.WriteAllText(saveTo, value);
        Console.WriteLine($"Saved to {saveTo}");
        _source = saveTo;
        return _value = value;
    }

    private static string Normalize(string? raw)
    {
        var s = (raw ?? "").Trim();
        if (s.StartsWith("session=", StringComparison.OrdinalIgnoreCase))
            s = s["session=".Length..];
        return s.Trim().TrimEnd(';').Trim();
    }
}

public sealed class AocException(string message) : Exception(message);
