// dotnet run              -> newest day
// dotnet run -- 5         -> day 5            dotnet run -- all  -> every day
// dotnet run -- new       -> scaffold next day + download input (waits for unlock)
// dotnet run -- -t        -> examples only    dotnet run -- -s   -> submit
return await AocRunner.RunAsync(args, year: 2026);
