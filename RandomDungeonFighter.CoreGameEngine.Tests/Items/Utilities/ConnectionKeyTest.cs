using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Utilities;

[TestFixture]
public sealed class ConnectionKeyTest
{
    [Test]
    public void Of_connectionInstance_matches_string_form()
    {
        var parent = EntityId.New();
        var child = EntityId.New();
        var conn = new ConnectionInstance(parent, child, AnchorKind.Major, "slot_a");

        var key = ConnectionKey.Of(conn);
        var expected = ConnectionKey.Of(parent.Value.ToString(), child.Value.ToString(), AnchorKind.Major.ToString(), "slot_a");

        Assert.That(key, Is.EqualTo(expected));
        Assert.That(ConnectionKey.Matches(conn, key), Is.True);
    }

    [Test]
    public void Matches_returns_false_for_different_key()
    {
        var conn = new ConnectionInstance(EntityId.New(), EntityId.New(), AnchorKind.Major, "x");
        Assert.That(ConnectionKey.Matches(conn, "other|key|Major|"), Is.False);
    }
}
