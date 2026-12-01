namespace Aoc.Harness;

/// <summary>
/// Base class for a puzzle day. Name the class <c>DayN</c> (e.g. <c>Day7</c>); the number is taken from the name.
/// Override <see cref="Part1"/> / <see cref="Part2"/>. Returning null (the default) means "not implemented yet".
/// The return type is object, so you can return int/long/string directly; overriding with
/// <c>public override string Part1(string input)</c> also works (covariant return).
/// </summary>
public abstract class Day
{
    public virtual object? Part1(string input) => null;

    public virtual object? Part2(string input) => null;
}
