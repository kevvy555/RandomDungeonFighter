using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.Godot.Game.Input;

namespace RandomDungeonFighter.Godot.Tests.Input;

public sealed class GodotInputActionSourceTest
{
    [Test]
    public void HeldKeysProduceMovementAndSinglePressEdge()
    {
        var source = new GodotInputActionSource(new DungeonKeyMap());
        source.SetKey(GameKey.W, true);
        source.BeginFrame(false);
        Assert.That(source.ReadMovement().Up, Is.True);
        Assert.That(source.WasPressed(InputAction.MoveUp), Is.True);
        source.BeginFrame(false);
        Assert.That(source.IsPressed(InputAction.MoveUp), Is.True);
        Assert.That(source.WasPressed(InputAction.MoveUp), Is.False);
        source.SetKey(GameKey.W, false);
        source.BeginFrame(false);
        Assert.That(source.ReadMovement().Up, Is.False);
    }

    [Test]
    public void UiCaptureSuppressesHeldKeysUntilReleased()
    {
        var source = new GodotInputActionSource(new DungeonKeyMap());
        source.SetKey(GameKey.I, true);
        source.BeginFrame(true);
        Assert.That(source.WasPressed(InputAction.ToggleInventory), Is.False);
        source.BeginFrame(false);
        Assert.That(source.IsPressed(InputAction.ToggleInventory), Is.False);
        source.SetKey(GameKey.I, false);
        source.SetKey(GameKey.I, true);
        source.BeginFrame(false);
        Assert.That(source.WasPressed(InputAction.ToggleInventory), Is.True);
    }

    [Test]
    public void AlternativeKeyPressAndShiftLocationRemainDistinct()
    {
        var source = new GodotInputActionSource(new DungeonKeyMap());
        source.SetKey(GameKey.Enter, true);
        source.BeginFrame(false);
        source.SetKey(GameKey.Space, true);
        source.SetKey(GameKey.RightShift, true);
        source.BeginFrame(false);
        Assert.That(source.WasPressed(InputAction.Confirm), Is.True);
        Assert.That(source.IsModifierHeld(InputModifier.Shift), Is.True);
        Assert.That(source.IsPressed(InputAction.Run), Is.False);
        source.SetKey(GameKey.LeftShift, true);
        source.BeginFrame(false);
        Assert.That(source.ReadMovement().Run, Is.True);
        source.Reset();
        Assert.That(source.ReadMovement().Run, Is.False);
    }
}
