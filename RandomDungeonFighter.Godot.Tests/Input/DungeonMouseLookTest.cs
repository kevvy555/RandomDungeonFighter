using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.Godot.Game.Input;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Tests.Input;

public sealed class DungeonMouseLookTest
{
    [TestCase(0f)]
    [TestCase(1.2f)]
    [TestCase(-2f)]
    public void StrafeAndMouseTurnAgreeWithCameraRight(float heading)
    {
        var forward=WorldCameraPose.LookDirection(heading,0);
        var right=forward.Cross(Vector3.Up).Normalized();
        var input=InputState.None with {StrafeRight=true};
        var motion=CharacterMovement.ResolveFacingDirection(
            DungeonMouseLook.Movement(input,PhysicalMovementContext.Underground),heading);
        var rendered=RenderCoordinateMapper.DirectionToRender(new Vector3(motion.X,motion.Y,0));
        Assert.That(rendered.Dot(right),Is.EqualTo(1).Within(.0001f));
        var left=CharacterMovement.ResolveFacingDirection(
            DungeonMouseLook.Movement(InputState.None with {StrafeLeft=true},PhysicalMovementContext.Underground),heading);
        Assert.That(RenderCoordinateMapper.DirectionToRender(new Vector3(left.X,left.Y,0)).Dot(right),
            Is.EqualTo(-1).Within(.0001f));
        var turned=WorldCameraPose.LookDirection(DungeonMouseLook.Turn(heading,50),0);
        Assert.That(turned.Dot(right),Is.GreaterThan(0));
    }

    [Test]
    public void OnlyUndergroundRemapsLegacyStrafeAndKeyboardTurn()
    {
        var input=InputState.None with {Up=true,StrafeLeft=true,TurnRight=true,Run=true,Jump=true};
        var mapped=DungeonMouseLook.Movement(input,PhysicalMovementContext.Underground);
        Assert.That(mapped,Is.EqualTo(input with {StrafeLeft=false,StrafeRight=true,TurnLeft=true,TurnRight=false}));
        Assert.That(DungeonMouseLook.Movement(input,PhysicalMovementContext.Surface),Is.EqualTo(input));
        Assert.That(DungeonMouseLook.Movement(input,PhysicalMovementContext.Space),Is.EqualTo(input));
    }
}
