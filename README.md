# Advent of Code 2026

C# solutions. Needs the .NET SDK (net10.0).

```
dotnet run              # newest day
dotnet run -- 5         # day 5
dotnet run -- all       # every day
dotnet run -- -t        # only the example tests
dotnet run -- --help
```

Puzzle inputs are not in the repo (AoC asks not to share them). On first run the harness asks
for your adventofcode.com `session` cookie and downloads your own input into `Inputs/`.
The cookie can also come from the `AOC_SESSION` env var or `%APPDATA%\aoc\session.txt`.

Example inputs for `[Test]` go in `Inputs/dayN_test.txt` (also not committed).

The harness itself is in `Harness/`.
