using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.Game.Input;

/// <summary>Adapts the legacy planar heading convention to the right-handed dungeon view.</summary>
public static class DungeonMouseLook
{
    public static float Turn(float heading,float horizontalPixels)
    {
        if(!float.IsFinite(heading)||!float.IsFinite(horizontalPixels))
            throw new ArgumentOutOfRangeException(nameof(horizontalPixels));
        // Core positive heading turns toward render +X; camera-right is -X at zero heading.
        return MathF.IEEERemainder(heading-horizontalPixels*WorldCameraControls.MouseSensitivity,MathF.Tau);
    }

    public static InputState Movement(InputState input,PhysicalMovementContext context)
        =>context==PhysicalMovementContext.Underground
            ?input with {StrafeLeft=input.StrafeRight,StrafeRight=input.StrafeLeft,
                TurnLeft=input.TurnRight,TurnRight=input.TurnLeft}
            :input;
}
