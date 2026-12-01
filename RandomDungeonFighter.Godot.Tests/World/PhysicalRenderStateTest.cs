using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Tests.World;

public sealed class PhysicalRenderStateTest
{
    [Test]
    public void IndividualCyclesKeepBloodCorpsesCreaturesAndEnvironmentIndependent()
    {
        var state=new PhysicalRenderState();
        state.Apply(InputAction.CycleBlood);
        state.Apply(InputAction.CycleBlood);
        Assert.That(state.Blood,Is.EqualTo(ComponentRenderMode.Invisible));
        Assert.That(state.Corpses,Is.EqualTo(ComponentRenderMode.FullGraphics));
        Assert.That(state.Environment,Is.EqualTo(ComponentRenderMode.FullGraphics));
        state.Apply(InputAction.CycleCreatures);
        Assert.That(state.Creatures,Is.EqualTo(ComponentRenderMode.Debug));
        state.Apply(InputAction.CycleCreatures);
        Assert.That(state.Creatures,Is.EqualTo(ComponentRenderMode.Invisible));
        state.Apply(InputAction.CycleBlood);
        Assert.That(state.Blood,Is.EqualTo(ComponentRenderMode.FullGraphics));
    }

    [Test]
    public void MasterRestoresFullBeforeSwitchingToDebugAndCoordinateToggleIsIndependent()
    {
        var state=new PhysicalRenderState();
        Assert.That(state.Creatures,Is.EqualTo(ComponentRenderMode.FullGraphics));
        Assert.That(state.Collision,Is.EqualTo(ComponentRenderMode.Invisible));
        Assert.That(state.Los,Is.EqualTo(ComponentRenderMode.Invisible));
        Assert.That(state.CombatDebug,Is.EqualTo(ComponentRenderMode.Invisible));
        state.Apply(InputAction.MasterDebugToggle);
        Assert.That(state.Creatures,Is.EqualTo(ComponentRenderMode.Debug));
        Assert.That(state.Environment,Is.EqualTo(ComponentRenderMode.Debug));
        Assert.That(state.Blood,Is.EqualTo(ComponentRenderMode.Debug));
        Assert.That(state.Corpses,Is.EqualTo(ComponentRenderMode.Debug));
        Assert.That(state.Collision,Is.EqualTo(ComponentRenderMode.Debug));
        Assert.That(state.Los,Is.EqualTo(ComponentRenderMode.Debug));
        Assert.That(state.CombatDebug,Is.EqualTo(ComponentRenderMode.Debug));
        state.Apply(InputAction.ToggleTileCoords);
        Assert.That(state.ShowTileCoordinates,Is.True);
        state.Apply(InputAction.MasterDebugToggle);
        Assert.That(state.ShowTileCoordinates,Is.True);
        Assert.That(state.Creatures,Is.EqualTo(ComponentRenderMode.FullGraphics));
        Assert.That(state.Collision,Is.EqualTo(ComponentRenderMode.Invisible));
        Assert.That(state.Los,Is.EqualTo(ComponentRenderMode.Invisible));
        Assert.That(state.CombatDebug,Is.EqualTo(ComponentRenderMode.Invisible));
        Assert.That(new PhysicalRenderState().ShowTileCoordinates,Is.False);
    }
}
