using System;
using System.Collections.Generic;
using System.Linq;

namespace RandomDungeonFighter.CoreGameEngine.Debugging;

public enum DebugLogSeverity
{
    Information,
    Warning,
    Error
}

public sealed record DebugLogEntry(
    DateTime Timestamp,
    DebugLogSeverity Severity,
    string Message,
    Exception? Exception)
{
    public string ToSingleLineString()
    {
        var line = $"[{Timestamp:HH:mm:ss}] {Severity}: {Message}";
        if (Exception is not null)
            line += $" | {Exception.GetType().Name}: {Exception.Message}";
        return line;
    }
}

public static class DebugLog
{
    private static readonly List<DebugLogEntry> EntriesInternal = new();
    private static readonly object Sync = new();

    public static event Action<DebugLogEntry>? EntryAdded;

    public static void Log(string message, DebugLogSeverity severity = DebugLogSeverity.Information, Exception? exception = null)
    {
        var entry = new DebugLogEntry(DateTime.Now, severity, message, exception);
        lock (Sync)
        {
            EntriesInternal.Add(entry);
        }

        EntryAdded?.Invoke(entry);
    }

    public static IReadOnlyList<DebugLogEntry> GetSnapshot()
    {
        lock (Sync)
        {
            return EntriesInternal.ToArray();
        }
    }

    public static string GetAllText()
    {
        var snapshot = GetSnapshot();
        return string.Join(Environment.NewLine, snapshot.Select(entry => entry.ToSingleLineString()));
    }
}
