using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.RegularExpressions;

namespace Aoc.Harness;

public static partial class AocRunner
{
    private const string Help = """
        usage: dotnet run -- [day|all] [options]
               dotnet run -- new [day]

          (no day)        run the highest DayN class
          <day>           run that day
          all             run every day
          new [day]       create DayN.cs + Inputs/dayN_test.txt and download the input
                          (default: the day after the highest existing one; waits for unlock)

          -t, --test      run only the [Test] examples
          -s, --submit [1|2]
                          submit the answer (default: the highest part that returns something);
                          refused if its tests fail or Inputs/answers.json already rules it out
          -h, --help      this text

        Session cookie: AOC_SESSION env var, cookie.txt in the project, or %APPDATA%\aoc\session.txt
        (you are prompted on first use and when it expires).
        """;

    private sealed class Options
    {
        public int? Day;
        public bool All, New, TestsOnly, Submit;
        public int? SubmitPart;
    }

    /// <param name="args">Command-line args from Program.cs.</param>
    /// <param name="year">Event year, used for downloads and submission.</param>
    /// <param name="contact">Optional contact (e.g. repo URL) sent in the User-Agent, as AoC asks automated tools to do.</param>
    public static async Task<int> RunAsync(string[] args, int year, string? contact = null)
    {
        Console.OutputEncoding = Encoding.UTF8;
        using var cts = new CancellationTokenSource();
        Console.CancelKeyPress += (_, e) => { e.Cancel = true; cts.Cancel(); };

        try
        {
            var opts = Parse(args);
            if (opts == null) { Console.WriteLine(Help); return 0; }

            var assembly = Assembly.GetEntryAssembly() ?? throw new AocException("No entry assembly.");
            var days = FindDays(assembly);
            var client = new AocClient(year, contact);

            if (opts.New)
            {
                var day = opts.Day ?? (days.Count == 0 ? 1 : days.Keys.Max() + 1);
                var ns = days.Values.FirstOrDefault()?.Namespace ?? SafeNamespace(assembly.GetName().Name ?? "Aoc");
                await Scaffolder.NewDayAsync(client, day, ns, cts.Token);
                return 0;
            }

            if (days.Count == 0)
                throw new AocException("No DayN classes found. Start with: dotnet run -- new 1");

            if (opts.All)
            {
                if (opts.Submit) throw new AocException("--submit works with a single day only.");
                var ok = true;
                foreach (var (day, type) in days)
                    ok &= await RunDayAsync(client, year, day, type, opts, cts.Token);
                return ok ? 0 : 1;
            }

            var selected = opts.Day ?? days.Keys.Max();
            if (!days.TryGetValue(selected, out var dayType))
                throw new AocException($"No Day{selected} class. Create it with: dotnet run -- new {selected}");
            return await RunDayAsync(client, year, selected, dayType, opts, cts.Token) ? 0 : 1;
        }
        catch (OperationCanceledException) when (cts.IsCancellationRequested)
        {
            Console.WriteLine("\nCancelled.");
            return 130;
        }
        catch (AocException e)
        {
            WriteColor(ConsoleColor.Red, e.Message);
            return 1;
        }
        catch (HttpRequestException e)
        {
            WriteColor(ConsoleColor.Red, $"Network error: {e.Message}");
            return 1;
        }
    }

    private static async Task<bool> RunDayAsync(AocClient client, int year, int day, Type type, Options opts, CancellationToken ct)
    {
        Console.WriteLine($"== {year} Day {day} ==");
        var log = AnswerLog.Load();
        var instance = (Day)Activator.CreateInstance(type)!; // one instance for both real parts, like before
        var answers = new Dictionary<int, string>();
        var testsPassed = new Dictionary<int, bool>();
        var ok = true;
        string? realInput = null;

        foreach (var part in new[] { 1, 2 })
        {
            Func<Day, string, object?> solve = part == 1 ? (d, s) => d.Part1(s) : (d, s) => d.Part2(s);
            var method = type.GetMethod($"Part{part}", [typeof(string)])!;

            var passed = RunTests(day, part, type, method, solve);
            testsPassed[part] = passed;
            ok &= passed;
            if (opts.TestsOnly)
            {
                if (!method.IsDefined(typeof(TestAttribute)))
                    WriteColor(ConsoleColor.DarkGray, $"  Part {part}: no [Test] examples");
                continue;
            }
            if (!passed)
            {
                WriteColor(ConsoleColor.Yellow, $"Part {part}: skipped real input - tests failed");
                continue;
            }

            realInput ??= await Inputs.GetRealAsync(client, day, ct);
            var (result, elapsed, error) = Invoke(solve, instance, realInput);
            if (error != null)
            {
                WriteColor(ConsoleColor.Red, $"Part {part}: threw {error.GetType().Name}: {error.Message}");
                Console.WriteLine(error.StackTrace);
                ok = false;
                continue;
            }
            if (result == null)
            {
                WriteColor(ConsoleColor.DarkGray, $"Part {part}: not implemented");
                continue;
            }

            answers[part] = result;
            Console.Write($"Part {part}: ");
            WriteColor(ConsoleColor.White, result, newLine: false);
            Console.Write($"  ({FormatTime(elapsed)})");
            if (log.Find(day, part)?.Correct is { } known)
            {
                if (known == result) WriteColor(ConsoleColor.Green, "  [accepted answer]", newLine: false);
                else { WriteColor(ConsoleColor.Red, $"  [differs from accepted {known}]", newLine: false); ok = false; }
            }
            Console.WriteLine();
        }

        if (opts.Submit && !opts.TestsOnly)
            ok &= await SubmitAsync(client, day, opts.SubmitPart, answers, testsPassed, log, ct);
        return ok;
    }

    /// <returns>false if any test failed or its example is missing.</returns>
    private static bool RunTests(int day, int part, Type type, MethodInfo method, Func<Day, string, object?> solve)
    {
        var ok = true;
        foreach (var test in method.GetCustomAttributes<TestAttribute>())
        {
            var label = test.Input != null ? "inline" : $"day{day}_test{test.File}.txt";
            var input = test.Input != null ? Inputs.Normalize(test.Input) : Inputs.GetTest(day, test.File);
            if (input == null)
            {
                WriteColor(ConsoleColor.Yellow, $"  test P{part} [{label}]: example missing - paste it into Inputs/{label}");
                ok = false;
                continue;
            }

            // Fresh instance per test so state left in fields cannot leak into the real run.
            var (result, elapsed, error) = Invoke(solve, (Day)Activator.CreateInstance(type)!, input);
            var prefix = $"  test P{part} [{label}]: ";
            if (error != null)
            {
                WriteColor(ConsoleColor.Red, $"{prefix}threw {error.GetType().Name}: {error.Message}");
                Console.WriteLine(error.StackTrace);
                ok = false;
            }
            else if (test.Expected == null)
                Console.WriteLine($"{prefix}{result ?? "null"}  ({FormatTime(elapsed)})");
            else if (result == test.Expected.Trim())
                WriteColor(ConsoleColor.Green, $"{prefix}PASS {result}  ({FormatTime(elapsed)})");
            else
            {
                WriteColor(ConsoleColor.Red, $"{prefix}FAIL expected {test.Expected}, got {result ?? "null"}");
                ok = false;
            }
        }
        return ok;
    }

    private static async Task<bool> SubmitAsync(AocClient client, int day, int? requestedPart,
        Dictionary<int, string> answers, Dictionary<int, bool> testsPassed, AnswerLog log, CancellationToken ct)
    {
        var part = requestedPart ?? (answers.Count == 0 ? 0 : answers.Keys.Max());
        if (part != 0 && !testsPassed[part])
        {
            WriteColor(ConsoleColor.Yellow, $"Not submitting part {part}: its tests failed.");
            return false;
        }
        if (part == 0 || !answers.TryGetValue(part, out var answer))
        {
            WriteColor(ConsoleColor.Yellow, part == 0 ? "Nothing to submit." : $"Part {part} has no answer to submit.");
            return false;
        }
        if (log.Veto(day, part, answer) is { } veto)
        {
            WriteColor(ConsoleColor.Yellow, $"Not submitting part {part}: {veto}");
            return log.Find(day, part)?.Correct == answer;
        }

        Console.WriteLine($"Submitting part {part}: {answer}");
        var res = await client.SubmitAsync(day, part, answer, ct);
        switch (res.Verdict)
        {
            case SubmitVerdict.Correct:
                log.RecordCorrect(day, part, answer);
                WriteColor(ConsoleColor.Green, "Correct!");
                return true;
            case SubmitVerdict.Wrong:
                log.RecordWrong(day, part, answer, res.TooHigh, res.TooLow);
                WriteColor(ConsoleColor.Red, res.Message);
                return false;
            case SubmitVerdict.WrongLevel:
                // Already solved (or part 1 not solved yet). Pull accepted answers so the log knows.
                var accepted = await client.GetAcceptedAnswersAsync(day, ct);
                for (var i = 0; i < accepted.Length; i++) log.RecordCorrect(day, i + 1, accepted[i]);
                WriteColor(ConsoleColor.Yellow, res.Message);
                if (accepted.Length >= part)
                    Console.WriteLine($"Accepted answer for part {part}: {accepted[part - 1]} (yours: {answer})");
                return accepted.Length >= part && accepted[part - 1] == answer;
            default:
                WriteColor(ConsoleColor.Yellow, res.Message);
                return false;
        }
    }

    private static (string? Result, TimeSpan Elapsed, Exception? Error) Invoke(Func<Day, string, object?> solve, Day day, string input)
    {
        var sw = Stopwatch.StartNew();
        try
        {
            var result = solve(day, input);
            sw.Stop();
            return (Format(result), sw.Elapsed, null);
        }
        catch (Exception e)
        {
            return (null, sw.Elapsed, e);
        }
    }

    private static string? Format(object? result) => result switch
    {
        null => null,
        string s => s.Length == 0 ? null : s,
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => result.ToString(),
    };

    private static string FormatTime(TimeSpan t) =>
        t.TotalMilliseconds < 1 ? $"{t.TotalMicroseconds:0} µs"
        : t.TotalSeconds < 1 ? $"{t.TotalMilliseconds:0.0} ms"
        : $"{t.TotalSeconds:0.00} s";

    private static SortedDictionary<int, Type> FindDays(Assembly assembly)
    {
        var days = new SortedDictionary<int, Type>();
        foreach (var t in assembly.GetTypes().Where(t => typeof(Day).IsAssignableFrom(t) && !t.IsAbstract))
        {
            var m = DayNumberRegex().Match(t.Name);
            if (!m.Success) continue;
            var n = int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            if (!days.TryAdd(n, t))
                throw new AocException($"Two classes for day {n}: {days[n].FullName} and {t.FullName}.");
        }
        return days;
    }

    private static Options? Parse(string[] args)
    {
        var o = new Options();
        for (var i = 0; i < args.Length; i++)
        {
            var a = args[i];
            switch (a.ToLowerInvariant())
            {
                case "-h" or "--help" or "help": return null;
                case "new": o.New = true; break;
                case "all": o.All = true; break;
                case "-t" or "--test": o.TestsOnly = true; break;
                case "-s" or "--submit":
                    o.Submit = true;
                    if (i + 1 < args.Length && args[i + 1] is "1" or "2") o.SubmitPart = int.Parse(args[++i]);
                    break;
                default:
                    if (int.TryParse(a, out var d) && d is >= 1 and <= 25) o.Day = d;
                    else throw new AocException($"Unknown argument '{a}'. Try --help.");
                    break;
            }
        }
        return o;
    }

    private static string SafeNamespace(string name)
    {
        var s = Regex.Replace(name, @"[^A-Za-z0-9_.]", "_");
        return char.IsDigit(s[0]) ? "_" + s : s;
    }

    private static void WriteColor(ConsoleColor color, string text, bool newLine = true)
    {
        var old = Console.ForegroundColor;
        Console.ForegroundColor = color;
        if (newLine) Console.WriteLine(text); else Console.Write(text);
        Console.ForegroundColor = old;
    }

    [GeneratedRegex(@"(\d+)$")]
    private static partial Regex DayNumberRegex();
}
