using System.Text;
using System.Text.RegularExpressions;

namespace AoC_2026;

public class Day5 : Day
{
    [Test("4268")]
    public override object? Part1(string input)
    {
        var buttons = input.Split(' ');
        var q = new Queue<(long value, int depth)>([(0, 0)]);
        HashSet<long> values = new([0]);
        while (q.Count > 0)
        {
            var current = q.Dequeue();
            if (current.depth >= 3)
            {
                continue;
            }
            foreach (var button in buttons)
            {
                var newValue = Press(current.value, button);
                if (values.Add(newValue))
                {
                    q.Enqueue((newValue, current.depth + 1));
                }
            }
        }

        return values.Sum();
    }

    static long Press(long value, string button, bool capped = false)
    {
        StringBuilder sb = new(value.ToString());
        if (button == "[bksp]")
        {
            sb.Remove(sb.Length - 1, 1);
        }
        else if (button == "[oct]")
        {
            sb.Clear();
            sb.Append(Convert.ToString(value, 8));
        }
        else
        {
            var numbers = Regex.Matches(button, @"\d+").Select(m => m.Value).ToList();
            if (button.Contains('/'))
            {
                long val = value / long.Parse(numbers[0]);
                sb.Clear();
                sb.Append(val);
            }
            else if (button.Contains('*'))
            {
                long val = value * long.Parse(numbers[0]);
                sb.Clear();
                sb.Append(val);
            }
            else if (button.Contains('+'))
            {
                long val = value + long.Parse(numbers[0]);
                sb.Clear();
                sb.Append(val);
            }
            else if (button.Contains("->"))
            {
                sb.Replace(numbers[0], numbers[1]);
            }
            else
            {
                sb.Append(numbers[0]);
            }
        }
        long newValue = long.TryParse(sb.ToString(), out long result) ? result : 0;
        return (newValue > 9999 && capped) ? value : newValue;
    }

    [Test("35332647")]
    public override object? Part2(string input)
    {
        var buttons = input.Split(' ');
        var q = new Queue<long>([0]);
        HashSet<long> values = new([0]);
        while (q.Count > 0)
        {
            var current = q.Dequeue();
            foreach (var button in buttons)
            {
                var newValue = Press(current, button, capped: true);
                if (values.Add(newValue))
                {
                    q.Enqueue(newValue);
                }
            }
        }

        return values.Sum();
    }
}
