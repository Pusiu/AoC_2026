using System.Globalization;
using System.Text.Json;

namespace Aoc.Harness;

/// <summary>
/// Inputs/answers.json - every answer submitted, so the harness can
/// (a) refuse to resend a known-wrong answer or one outside known too-high/too-low bounds,
/// (b) flag regressions when you refactor a solved day.
/// </summary>
internal sealed class AnswerLog
{
    public sealed class Part
    {
        public string? Correct { get; set; }
        public List<string> Wrong { get; set; } = [];
        /// <summary>Smallest answer AoC called "too high".</summary>
        public long? TooHigh { get; set; }
        /// <summary>Largest answer AoC called "too low".</summary>
        public long? TooLow { get; set; }
    }

    private static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private static string FilePath => ProjectPaths.Input("answers.json");

    // day -> part -> log
    private readonly Dictionary<int, Dictionary<int, Part>> _days;

    private AnswerLog(Dictionary<int, Dictionary<int, Part>> days) => _days = days;

    public static AnswerLog Load() =>
        new(File.Exists(FilePath)
            ? JsonSerializer.Deserialize<Dictionary<int, Dictionary<int, Part>>>(File.ReadAllText(FilePath), Json) ?? []
            : []);

    public void Save()
    {
        Directory.CreateDirectory(ProjectPaths.InputDir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(_days, Json));
    }

    public Part? Find(int day, int part) =>
        _days.TryGetValue(day, out var parts) && parts.TryGetValue(part, out var p) ? p : null;

    public Part Get(int day, int part)
    {
        if (!_days.TryGetValue(day, out var parts)) _days[day] = parts = [];
        if (!parts.TryGetValue(part, out var p)) parts[part] = p = new Part();
        return p;
    }

    /// <summary>Reason not to submit this answer, or null if it is worth a try.</summary>
    public string? Veto(int day, int part, string answer)
    {
        var p = Find(day, part);
        if (p == null) return null;
        if (p.Correct != null)
            return p.Correct == answer
                ? $"Already solved - {answer} is the accepted answer."
                : $"Already solved with {p.Correct}; {answer} differs.";
        if (p.Wrong.Contains(answer))
            return $"{answer} was already rejected.";
        if (long.TryParse(answer, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
        {
            if (p.TooHigh is { } hi && n >= hi) return $"{answer} >= {hi}, which AoC already called too high.";
            if (p.TooLow is { } lo && n <= lo) return $"{answer} <= {lo}, which AoC already called too low.";
        }
        return null;
    }

    public void RecordWrong(int day, int part, string answer, bool tooHigh, bool tooLow)
    {
        var p = Get(day, part);
        if (!p.Wrong.Contains(answer)) p.Wrong.Add(answer);
        if (long.TryParse(answer, NumberStyles.Integer, CultureInfo.InvariantCulture, out var n))
        {
            if (tooHigh && (p.TooHigh == null || n < p.TooHigh)) p.TooHigh = n;
            if (tooLow && (p.TooLow == null || n > p.TooLow)) p.TooLow = n;
        }
        Save();
    }

    public void RecordCorrect(int day, int part, string answer)
    {
        Get(day, part).Correct = answer;
        Save();
    }
}
