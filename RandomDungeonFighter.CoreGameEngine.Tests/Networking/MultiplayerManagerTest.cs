using RandomDungeonFighter.CoreGameEngine.Networking;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Networking;

[TestFixture]
public sealed class MultiplayerManagerTest
{
    [Test]
    public void New_manager_is_not_connected()
    {
        using var manager = new MultiplayerManager();
        Assert.That(manager.IsConnected, Is.False);
    }

    [Test]
    public void Dispose_without_starting_does_not_throw()
    {
        var manager = new MultiplayerManager();
        Assert.DoesNotThrow(() => manager.Dispose());
    }
}
