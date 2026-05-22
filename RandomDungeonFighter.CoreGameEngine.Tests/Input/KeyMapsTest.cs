using RandomDungeonFighter.CoreGameEngine.Input;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Input;

[TestFixture]
public sealed class KeyMapsTest
{
    [Test]
    public void AssemblyKeyMap_exposes_confirm_and_cancel()
    {
        var map = new AssemblyKeyMap();
        Assert.Multiple(() =>
        {
            Assert.That(map.Bindings, Does.ContainKey(InputAction.Confirm));
            Assert.That(map.Bindings[InputAction.Confirm], Does.Contain(GameKey.Enter));
            Assert.That(map.Bindings[InputAction.Cancel], Does.Contain(GameKey.Escape));
        });
    }

    [Test]
    public void ProcessingKeyMap_exposes_confirm_and_cancel()
    {
        var map = new ProcessingKeyMap();
        Assert.That(map.Bindings.Keys, Is.EquivalentTo(new[] { InputAction.Confirm, InputAction.Cancel }));
    }

    [Test]
    public void DungeonKeyMap_has_unique_action_keys()
    {
        var map = new DungeonKeyMap();
        var keys = map.Bindings.Keys.ToList();
        Assert.That(keys, Is.Unique);
        Assert.That(map.Bindings, Does.ContainKey(InputAction.MoveUp));
        Assert.That(map.Bindings[InputAction.MoveUp], Does.Contain(GameKey.W));
    }
}
