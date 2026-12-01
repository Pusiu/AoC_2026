namespace Aoc.Harness;

internal static class Scaffolder
{
    /// <summary>Creates DayN.cs + an empty Inputs/dayN_test.txt, then grabs the real input (waiting for unlock if needed).</summary>
    public static async Task NewDayAsync(AocClient client, int day, string ns, CancellationToken ct)
    {
        var dayFile = Path.Combine(ProjectPaths.ProjectDir, $"Day{day}.cs");
        if (File.Exists(dayFile))
            Console.WriteLine($"Day{day}.cs already exists - left as is.");
        else
        {
            await File.WriteAllTextAsync(dayFile, Template(day, ns), ct);
            Console.WriteLine($"Created Day{day}.cs");
        }

        var testFile = Inputs.TestFile(day);
        if (!File.Exists(testFile))
        {
            Directory.CreateDirectory(ProjectPaths.InputDir);
            await File.WriteAllTextAsync(testFile, "", ct);
            Console.WriteLine($"Created Inputs/{Path.GetFileName(testFile)} - paste the example there.");
        }

        Console.WriteLine($"Puzzle: {client.PuzzleUrl(day)}");
        await Inputs.GetRealAsync(client, day, ct);
        Console.WriteLine($"Input saved to Inputs/day{day}.txt");
    }

    private static string Template(int day, string ns) => $$"""
        namespace {{ns}};

        public class Day{{day}} : Day
        {
            [Test]
            public override object? Part1(string input)
            {
                var lines = input.Split('\n');
                return null;
            }

            [Test]
            public override object? Part2(string input)
            {
                var lines = input.Split('\n');
                return null;
            }
        }

        """;
}
