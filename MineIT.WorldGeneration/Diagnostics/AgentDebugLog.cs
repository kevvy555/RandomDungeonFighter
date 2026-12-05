using System.Text.Json;

namespace MineIT.WorldGeneration.Diagnostics;

public static class AgentDebugLog
{
    private const string SessionId = "505efa";

    public static void Write(string hypothesisId, string location, string message, object data, string runId = "post-fix")
    {
        try
        {
            var payload = JsonSerializer.Serialize(new
            {
                sessionId = SessionId,
                runId,
                hypothesisId,
                location,
                message,
                data,
                timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            });
            File.AppendAllText(ResolveLogPath(), payload + Environment.NewLine);
        }
        catch
        {
            // Debug-only logging must not affect gameplay.
        }
    }

    private static string ResolveLogPath()
    {
        var dir = AppContext.BaseDirectory;
        for (var depth = 0; depth < 6; depth++)
        {
            var parent = Directory.GetParent(dir);
            if (parent is null)
                break;
            dir = parent.FullName;
        }

        return Path.Combine(dir, "debug-505efa.log");
    }
}
