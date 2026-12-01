using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

public readonly record struct WorldCameraPose(Vector3 Position, Vector3 Target, Vector3 Up)
{
    /// <summary>Pick on the occupied elevation, then aim from the actor, not the offset camera.</summary>
    public static Vector3 UndergroundAim(Vector3 rayOrigin, Vector3 rayDirection, Vector3 playerPoint, Vector3 fallback)
    {
        if (Math.Abs(rayDirection.Y) > .00001f)
        {
            var distance = (playerPoint.Y-rayOrigin.Y)/rayDirection.Y;
            if (distance >= 0)
            {
                var delta=rayOrigin+rayDirection*distance-playerPoint;
                delta.Y=0;
                if(delta.LengthSquared()>.00001f)return delta.Normalized();
            }
        }
        return fallback;
    }

    public static Vector3 LookDirection(float heading,float pitch)
    {
        var forward=new Vector3(MathF.Sin(heading),0,MathF.Cos(heading));
        return forward*MathF.Cos(pitch)+Vector3.Up*MathF.Sin(pitch);
    }

    public static WorldCameraPose Resolve(PhysicalPlayerView player, RenderCoordinateMapper mapper,
        CelestialBodyVisual? body,bool firstPerson=false,float lookPitch=0)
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
            if(firstPerson)return new(point,point+LookDirection(player.FacingAngle,lookPitch),up);
            // Keep the actor framed while mouse pitch changes the chase-camera elevation.
            if(lookPitch==0)return new(point+(up*3.2f-forward*1.8f)*scale,point,up);
            var elevation=Math.Clamp(MathF.Atan2(3.2f,1.8f)-lookPitch,.26f,1.4f);
            var distance=MathF.Sqrt(3.2f*3.2f+1.8f*1.8f);
            return new(point+(up*MathF.Sin(elevation)-forward*MathF.Cos(elevation))*distance*scale,point,up);
        }
        return new(point - forward*5*scale + up*2*scale, point+forward*12*scale, up);
    }
}
