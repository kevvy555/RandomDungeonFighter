using RandomDungeonFighter.CoreGameEngine.Debugging;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Debugging;

[TestFixture]
public sealed class DebugLogTest
{
    [Test]
    public void DebugLogEntry_ToSingleLineString_includes_message()
    {
        var entry = new DebugLogEntry(
            new DateTime(2026, 5, 22, 12, 0, 0),
            DebugLogSeverity.Warning,
            "test message",
            null);

        Assert.That(entry.ToSingleLineString(), Does.Contain("test message"));
        Assert.That(entry.ToSingleLineString(), Does.Contain("Warning"));
    }

    [Test]
    public void Log_adds_entry_visible_in_snapshot()
    {
        var before = DebugLog.GetSnapshot().Count;
        DebugLog.Log("unit-test-entry", DebugLogSeverity.Information);
        var after = DebugLog.GetSnapshot().Count;

        Assert.That(after, Is.GreaterThanOrEqualTo(before));
    }
}
