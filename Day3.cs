namespace AoC_2026;

public class Day3 : Day
{
    public override object? Part1(string input) => CountSquares(input, rotated: false);

    static int CountSquares(string input, bool rotated)
    {
        var points = input.Split('\n')
            .SelectMany((row, y) => row.TrimEnd('\r').Select((ch, x) => (ch, x, y)))
            .Where(p => p.ch == '#')
            .Select(p => (p.x, p.y))
            .ToHashSet();

        return (from a in points
                from b in points
                where a != b
                let dx = b.x - a.x
                let dy = b.y - a.y
                let rx = -dy
                let ry = dx
                where rotated || dx == 0 || dy == 0
                where points.Contains((b.x + rx, b.y + ry))
                   && points.Contains((a.x + rx, a.y + ry))
                select 1).Count() / 4;
    }

    public override object? Part2(string input) => CountSquares(input, rotated: true);

}
