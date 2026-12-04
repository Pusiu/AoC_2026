namespace AoC_2026;

public class Day4 : Day
{
    public override object? Part1(string input)
    {
        var lines = input.Split('\n');
        return lines.Sum(Solve);
    }

    int Solve(string line)
    {
        for (int patternLength = 1; patternLength <= line.Length; patternLength++)
        {
            var pattern = Enumerable.Repeat('?', patternLength).ToArray();
            bool isValidPattern = true;
            for (int i = 0; i < line.Length; i++)
            {
                if (line[i] == '?')
                    continue;

                var c = pattern[i % patternLength];
                if (c == '?')
                    pattern[i % patternLength] = line[i];
                else if (c != line[i])
                {
                    isValidPattern = false;
                    break;
                }
            }
            if (isValidPattern)
                return patternLength;
        }
        return 0;
    }

    public override object? Part2(string input)
    {
        var line = input.Replace("\n", "");
        return Solve(line);
    }
}
