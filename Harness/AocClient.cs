using System.Net;
using System.Text.RegularExpressions;

namespace Aoc.Harness;

internal enum SubmitVerdict { Correct, Wrong, TooSoon, WrongLevel, Unknown }

internal sealed record SubmitResult(SubmitVerdict Verdict, string Message, bool TooHigh = false, bool TooLow = false);

internal sealed partial class AocClient(int year, string? contact)
{
    private static readonly HttpClient Http = new()
    {
        BaseAddress = new Uri("https://adventofcode.com/"),
        Timeout = TimeSpan.FromSeconds(30),
    };

    // AoC's maintainer asks automated tools to identify themselves (ideally with contact info).
    private string UserAgent => contact is { Length: > 0 }
        ? $"Aoc.Harness/1.0 (personal .NET harness; {contact})"
        : "Aoc.Harness/1.0 (personal .NET harness)";

    /// <summary>Puzzles unlock at midnight US Eastern (UTC-5).</summary>
    public static DateTimeOffset UnlockTime(int year, int day) => new(year, 12, day, 0, 0, 0, TimeSpan.FromHours(-5));

    public string PuzzleUrl(int day) => $"https://adventofcode.com/{year}/day/{day}";

    public async Task WaitForUnlockAsync(int day, CancellationToken ct)
    {
        var unlock = UnlockTime(year, day);
        var left = unlock - DateTimeOffset.UtcNow;
        if (left <= TimeSpan.Zero) return;
        if (left > TimeSpan.FromHours(24))
            throw new AocException($"Day {day} unlocks {unlock.ToLocalTime():yyyy-MM-dd HH:mm} - more than a day away.");

        Console.WriteLine($"Day {day} unlocks at {unlock.ToLocalTime():HH:mm:ss}. Waiting (Ctrl+C to abort)...");
        while ((left = unlock - DateTimeOffset.UtcNow) > TimeSpan.Zero)
        {
            Console.Write($"\r  {(int)left.TotalHours:00}:{left:mm\\:ss} left ");
            await Task.Delay(left < TimeSpan.FromSeconds(1) ? left : TimeSpan.FromSeconds(1), ct);
        }
        Console.WriteLine("\r  unlocked!          ");
        // Small jitter so we are not part of the exact-midnight stampede.
        await Task.Delay(TimeSpan.FromSeconds(1 + Random.Shared.NextDouble()), ct);
    }

    public async Task<string> FetchInputAsync(int day, CancellationToken ct)
    {
        await WaitForUnlockAsync(day, ct);
        Console.WriteLine($"Downloading input for day {day}...");
        var (status, body) = await SendAsync(() => new HttpRequestMessage(HttpMethod.Get, $"{year}/day/{day}/input"), ct);
        if (status == HttpStatusCode.OK) return body;
        if (status == HttpStatusCode.NotFound)
            throw new AocException($"Input for {year} day {day} not found (404). Not unlocked yet, or wrong year?");
        throw new AocException($"Downloading input failed: HTTP {(int)status} {Shorten(body)}");
    }

    public async Task<SubmitResult> SubmitAsync(int day, int level, string answer, CancellationToken ct)
    {
        var (status, body) = await SendAsync(() => new HttpRequestMessage(HttpMethod.Post, $"{year}/day/{day}/answer")
        {
            Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["level"] = level.ToString(),
                ["answer"] = answer,
            }),
        }, ct);
        if (status != HttpStatusCode.OK)
            throw new AocException($"Submit failed: HTTP {(int)status} {Shorten(body)}");

        var article = ArticleRegex().Match(body) is { Success: true } m ? m.Groups[1].Value : body;
        var text = WhitespaceRegex().Replace(WebUtility.HtmlDecode(TagRegex().Replace(article, "")), " ").Trim();

        if (text.Contains("That's the right answer", StringComparison.OrdinalIgnoreCase))
            return new(SubmitVerdict.Correct, text);
        if (text.Contains("not the right answer", StringComparison.OrdinalIgnoreCase))
            return new(SubmitVerdict.Wrong, text,
                TooHigh: text.Contains("too high", StringComparison.OrdinalIgnoreCase),
                TooLow: text.Contains("too low", StringComparison.OrdinalIgnoreCase));
        if (text.Contains("answer too recently", StringComparison.OrdinalIgnoreCase))
            return new(SubmitVerdict.TooSoon, text);
        if (text.Contains("right level", StringComparison.OrdinalIgnoreCase))
            return new(SubmitVerdict.WrongLevel, text);
        return new(SubmitVerdict.Unknown, text);
    }

    /// <summary>Answers already accepted for this day, scraped from the puzzle page ("Your puzzle answer was ...").</summary>
    public async Task<string[]> GetAcceptedAnswersAsync(int day, CancellationToken ct)
    {
        var (status, body) = await SendAsync(() => new HttpRequestMessage(HttpMethod.Get, $"{year}/day/{day}"), ct);
        if (status != HttpStatusCode.OK) return [];
        return AcceptedRegex().Matches(body).Select(x => WebUtility.HtmlDecode(x.Groups[1].Value)).ToArray();
    }

    private async Task<(HttpStatusCode, string)> SendAsync(Func<HttpRequestMessage> makeRequest, CancellationToken ct)
    {
        // Two attempts: if AoC rejects the cookie, ask for a fresh one once.
        for (var attempt = 0; ; attempt++)
        {
            using var request = makeRequest();
            request.Headers.TryAddWithoutValidation("Cookie", $"session={Session.Get()}");
            request.Headers.TryAddWithoutValidation("User-Agent", UserAgent);

            using var response = await Http.SendAsync(request, ct);
            var body = await response.Content.ReadAsStringAsync(ct);

            // AoC answers 400 ("Puzzle inputs differ by user. Please log in...") for a missing/expired
            // cookie and 500 for a malformed one; a POST without login redirects to the login page.
            var rejected = response.StatusCode is HttpStatusCode.BadRequest or HttpStatusCode.InternalServerError
                           || body.Contains("Please log in", StringComparison.OrdinalIgnoreCase)
                           || (request.Method == HttpMethod.Post && body.Contains("[Log In]") && !body.Contains("<article"));
            if (!rejected) return (response.StatusCode, body);
            if (attempt > 0) throw new AocException($"AoC still rejects the session cookie (HTTP {(int)response.StatusCode}).");
            Session.Replace($"AoC rejected the session cookie (HTTP {(int)response.StatusCode}) - it is probably expired.");
        }
    }

    private static string Shorten(string s)
    {
        s = s.Trim();
        return s.Length > 200 ? s[..200] + "..." : s;
    }

    [GeneratedRegex(@"<article[^>]*>(.*?)</article>", RegexOptions.Singleline)]
    private static partial Regex ArticleRegex();

    [GeneratedRegex(@"<[^>]+>")]
    private static partial Regex TagRegex();

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();

    [GeneratedRegex(@"Your puzzle answer was <code>(.*?)</code>")]
    private static partial Regex AcceptedRegex();
}
