using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

public readonly record struct WorldCameraPose(Vector3 Position, Vector3 Target, Vector3 Up)
{
    public static WorldCameraPose Resolve(PhysicalPlayerView player, RenderCoordinateMapper mapper,
        CelestialBodyVisual? body)
    {
        var point = mapper.ToRender(player.Position);
        var scale = mapper.UnitsPerTile;
        var up = Vector3.Up;
        var forward = new Vector3(MathF.Sin(player.FacingAngle),0,MathF.Cos(player.FacingAngle));
        if (player.Context == PhysicalMovementContext.Surface && body is not null)
        {
            var radial = point - body.RenderCenter(mapper);
            if (radial.LengthSquared() > .00001f) up = radial.Normalized();
            var east = Vector3.Up.Cross(up);
            if (east.LengthSquared() < .00001f) east = Vector3.Right;
            east = east.Normalized();
            var north = up.Cross(east).Normalized();
            forward = (north*MathF.Cos(player.FacingAngle)+east*MathF.Sin(player.FacingAngle)).Normalized();
            return new(point + (up*3.5f-forward*5)*scale, point+up*.7f*scale, up);
        }
        if (player.Context == PhysicalMovementContext.Underground)
        {
            // Legacy generated levels are currently one voxel high. Camera stays in the
            // occupied cell until physical character-height and ceiling rules are migrated.
            var eye = point + up*.5f*scale;
            return new(eye,eye+forward,up);
        }
        return new(point - forward*5*scale + up*2*scale, point+forward*12*scale, up);
    }
}
