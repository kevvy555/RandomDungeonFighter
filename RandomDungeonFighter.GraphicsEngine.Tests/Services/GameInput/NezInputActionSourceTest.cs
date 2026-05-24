using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework.Input;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.GraphicsEngine.Services.GameInput;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.GameInput;

[TestFixture]
public sealed class NezInputActionSourceTest
{
    private static IReadOnlyDictionary<GameKey, Keys> GetXnaKeyMap()
    {
        var field = typeof(NezInputActionSource).GetField(
            "XnaKeyMap",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.That(field, Is.Not.Null);
        return (IReadOnlyDictionary<GameKey, Keys>)field!.GetValue(null)!;
    }

    private static void SetKeyboardStates(NezInputActionSource source, KeyboardState current, KeyboardState previous)
    {
        var type = typeof(NezInputActionSource);
        type.GetField("_current", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(source, current);
        type.GetField("_previous", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(source, previous);
    }

    [Test]
    public void DungeonKeyMap_bindings_map_to_XNA_keys()
    {
        var xnaMap = GetXnaKeyMap();
        var dungeonMap = new DungeonKeyMap();

        foreach (var (_, gameKeys) in dungeonMap.Bindings)
        {
            foreach (var gameKey in gameKeys)
                Assert.That(xnaMap.ContainsKey(gameKey), Is.True, $"Missing XNA mapping for {gameKey}");
        }
    }

    [Test]
    public void IsPressed_ReturnsTrue_when_bound_key_is_down()
    {
        var source = new NezInputActionSource(new DungeonKeyMap());
        SetKeyboardStates(source, new KeyboardState(Keys.W), new KeyboardState());

        Assert.That(source.IsPressed(InputAction.MoveUp), Is.True);
    }

    [Test]
    public void WasPressed_ReturnsTrue_only_on_transition_to_down()
    {
        var source = new NezInputActionSource(new DungeonKeyMap());
        SetKeyboardStates(source, new KeyboardState(Keys.Enter), new KeyboardState(Keys.Enter));
        Assert.That(source.WasPressed(InputAction.Confirm), Is.False);

        SetKeyboardStates(source, new KeyboardState(Keys.Enter), new KeyboardState());
        Assert.That(source.WasPressed(InputAction.Confirm), Is.True);
    }

    [Test]
    public void IsModifierHeld_Shift_reflects_left_or_right_shift()
    {
        var source = new NezInputActionSource(new DungeonKeyMap());
        SetKeyboardStates(source, new KeyboardState(Keys.LeftShift), new KeyboardState());
        Assert.That(source.IsModifierHeld(InputModifier.Shift), Is.True);

        SetKeyboardStates(source, new KeyboardState(Keys.RightShift), new KeyboardState());
        Assert.That(source.IsModifierHeld(InputModifier.Shift), Is.True);

        SetKeyboardStates(source, new KeyboardState(), new KeyboardState());
        Assert.That(source.IsModifierHeld(InputModifier.Shift), Is.False);
    }

    [Test]
    public void IsPressed_UnboundAction_ReturnsFalse()
    {
        var source = new NezInputActionSource(new DungeonKeyMap());
        SetKeyboardStates(source, new KeyboardState(Keys.A, Keys.B, Keys.C, Keys.D, Keys.E, Keys.F, Keys.G, Keys.H, Keys.I, Keys.J, Keys.K, Keys.L, Keys.M, Keys.N, Keys.O, Keys.P, Keys.Q, Keys.R, Keys.S, Keys.T, Keys.U, Keys.V, Keys.W, Keys.X, Keys.Y, Keys.Z), new KeyboardState());
        Assert.That(source.IsPressed((InputAction)9999), Is.False);
    }
}
