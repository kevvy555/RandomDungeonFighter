using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Game.Input;

/// <summary>Adapts physical ground heading conventions to right-handed camera-relative input.</summary>
public static class DungeonMouseLook
{
    public static bool SupportsMouseLook(PhysicalMovementContext context,bool firstPerson)
        =>context==PhysicalMovementContext.Underground||context==PhysicalMovementContext.Surface&&firstPerson;

    public static float Turn(float heading,float horizontalPixels,
        PhysicalMovementContext context=PhysicalMovementContext.Underground)
    {
        if(!float.IsFinite(heading)||!float.IsFinite(horizontalPixels))
            throw new ArgumentOutOfRangeException(nameof(horizontalPixels));
        // Surface positive heading points east (camera-right); underground positive heading points camera-left.
        // Remainder wraps rather than clamps, so repeated revolutions are continuous.
        var sign=context switch
        {
            PhysicalMovementContext.Surface=>1f,
            PhysicalMovementContext.Underground=>-1f,
            _=>throw new ArgumentOutOfRangeException(nameof(context))
        };
        return MathF.IEEERemainder(heading+sign*horizontalPixels*WorldCameraControls.MouseSensitivity,MathF.Tau);
    }

    public static InputState Movement(InputState input,PhysicalMovementContext context)
        =>context==PhysicalMovementContext.Underground
            ?input with {StrafeLeft=input.StrafeRight,StrafeRight=input.StrafeLeft,
                TurnLeft=input.TurnRight,TurnRight=input.TurnLeft}
            :input;
}
