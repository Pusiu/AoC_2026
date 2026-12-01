namespace AoC_2026;

public class Day1 : Day
{
    [Test]
    public override object? Part1(string input)
    {
        return input.Split('\n')
            .Select(int.Parse)
            .GroupBy(x => x)
            .OrderByDescending(x => x.Count())
            .Take(3)
            .Select(x => x.Key)
            .Aggregate((a, b) => a * b);
    }

    [Test]
    public override object? Part2(string input)
    {
        return input.Split('\n')
            .Select(int.Parse)
            .GroupBy(x => x)
            .OrderBy(x => x.Count())
            .Take(3)
            .Select(x => x.Key)
            .Aggregate((a, b) => a * b);
    }
}
