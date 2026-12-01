using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;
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

    public static Vector3 SurfaceUp(Vector3 point,Vector3 center)
    {
        var radial=point-center;
        return radial.LengthSquared()>.00001f?radial.Normalized():Vector3.Up;
    }

    public static Vector3 SurfaceLookDirection(Vector3 up,float heading,float pitch)
    {
        // Match Core's tangent frame, including its pole fallback (Core +Y maps to render -Z).
        var east=Vector3.Up.Cross(up);
        if(east.LengthSquared()<1e-8f)east=Vector3.Forward;
        east=east.Normalized();
        var north=up.Cross(east).Normalized();
        var forward=north*MathF.Cos(heading)+east*MathF.Sin(heading);
        return (forward*MathF.Cos(pitch)+up*MathF.Sin(pitch)).Normalized();
    }

    /// <summary>Same upright actor frame as the world character rig; the
    /// camera's pitch is deliberately not part of the body transform.</summary>
    public static WorldCameraPose ActorFrame(PhysicalPlayerView player,RenderCoordinateMapper mapper,CelestialBodyVisual? body)
    {
        var point=mapper.ToRender(player.Position);
        var up=player.Context==PhysicalMovementContext.Surface&&body is not null
            ?SurfaceUp(point,body.RenderCenter(mapper)):Vector3.Up;
        var forward=player.Context==PhysicalMovementContext.Surface&&body is not null
            ?SurfaceLookDirection(up,player.FacingAngle,0):LookDirection(player.FacingAngle,0);
        return new(point,point+forward,up);
    }

    public Vector3 ProjectRigPoint(System.Numerics.Vector3 metres,float renderUnitsPerMetre)
    {
        var forward=(Target-Position).Normalized();
        var right=Up.Cross(forward).Normalized();
        return Position+(right*metres.X+Up*metres.Y+forward*metres.Z)*renderUnitsPerMetre;
    }

    public static WorldCameraPose Resolve(PhysicalPlayerView player, RenderCoordinateMapper mapper,
        CelestialBodyVisual? body,bool firstPerson=false,float lookPitch=0,PhysicalRigSnapshot? snapshot=null)
    {
        if(firstPerson&&snapshot is {UsesAnatomicalScale:true,IsDead:false}&&
           (player.Context==PhysicalMovementContext.Underground||player.Context==PhysicalMovementContext.Surface&&body is not null))
        {
            var actor=ActorFrame(player,mapper,body);
            var eye=actor.ProjectRigPoint(snapshot.EyeAnchor(),snapshot.Scale*mapper.UnitsPerTile);
            var look=player.Context==PhysicalMovementContext.Surface
                ?SurfaceLookDirection(actor.Up,player.FacingAngle,lookPitch):LookDirection(player.FacingAngle,lookPitch);
            return new(eye,eye+look,actor.Up);
        }
        var point = mapper.ToRender(player.Position);
        var scale = mapper.UnitsPerTile;
        var up = Vector3.Up;
        var forward = new Vector3(MathF.Sin(player.FacingAngle),0,MathF.Cos(player.FacingAngle));
        if (player.Context == PhysicalMovementContext.Surface && body is not null)
        {
            up=SurfaceUp(point,body.RenderCenter(mapper));
            forward=SurfaceLookDirection(up,player.FacingAngle,0);
            if(firstPerson)
            {
                var eye=point+up*.35f*scale;
                return new(eye,eye+SurfaceLookDirection(up,player.FacingAngle,lookPitch),up);
            }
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
