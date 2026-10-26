namespace AStoryWealth.Core;

public enum LogLevel { Info, Warn, Error }

/// <summary>Reads the level out of a log line ("2026-10-26 13:00:44 [WARN ] [download] ...") so the install page can colour it.</summary>
public static class LogLines
{
    public static LogLevel Level(string line)
    {
        // the level sits in the first bracket, after the time stamp; a mod name later in the line must not count
        var open = line.IndexOf('[');
        if (open < 0 || open > 24) return LogLevel.Info;
        var close = line.IndexOf(']', open);
        if (close < 0) return LogLevel.Info;
        var tag = line[(open + 1)..close].Trim();
        return tag.Equals("ERROR", StringComparison.OrdinalIgnoreCase) ? LogLevel.Error
            : tag.Equals("WARN", StringComparison.OrdinalIgnoreCase) ? LogLevel.Warn
            : LogLevel.Info;
    }

    public static bool IsProblem(string line) => Level(line) != LogLevel.Info;
}
