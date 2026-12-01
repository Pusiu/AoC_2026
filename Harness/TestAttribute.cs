namespace Aoc.Harness;

/// <summary>
/// Runs the part against example input before the real one.
/// <list type="bullet">
/// <item><c>[Test]</c> - just print the result on <c>Inputs/dayN_test.txt</c>.</item>
/// <item><c>[Test("142")]</c> - also compare with the expected answer; the real input only runs if it passes.</item>
/// <item><c>[Test("281", File = "2")]</c> - use <c>Inputs/dayN_test2.txt</c> instead.</item>
/// <item><c>[Test("7", Input = "1abc2\npqr3stu8vwx")]</c> - inline example, no file needed.</item>
/// </list>
/// Stack several attributes to run several examples.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
public sealed class TestAttribute(string? expected = null) : Attribute
{
    public string? Expected { get; } = expected;

    /// <summary>Suffix of the test file: <c>dayN_test{File}.txt</c>.</summary>
    public string File { get; set; } = "";

    /// <summary>Inline example input; takes precedence over <see cref="File"/>.</summary>
    public string? Input { get; set; }
}
