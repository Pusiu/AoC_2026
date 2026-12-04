namespace AoC_2026;

public class Day2 : Day
{
    readonly string pattern = "roygbv";

    public override object? Part1(string input)
    {
        return (pattern[0] + input).Zip(input, GetDistance).Sum();
    }

    int GetDistance(char currentChar, char nextChar)
    {
        int currentIndex = pattern.IndexOf(currentChar);
        int nextIndex = pattern.IndexOf(nextChar);
        return (nextIndex - currentIndex + pattern.Length - 1) % pattern.Length + 1;
    }

    public override object? Part2(string input)
    {
        var possibilities = input.ToList();
        char currentChar = pattern[0];
        int totalDistance = 0;

        while (possibilities.Count > 0)
        {
            char nextChar = possibilities.MaxBy(c => GetDistance(currentChar, c));
            totalDistance += GetDistance(currentChar, nextChar);
            possibilities.Remove(nextChar);
            currentChar = nextChar;
        }
        return totalDistance;
    }
}
