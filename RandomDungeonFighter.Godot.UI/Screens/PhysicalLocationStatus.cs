using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.Godot.UI.Screens;

/// <summary>Read-only location information derived from canonical coordinates.
/// No scene or controller state is mutated to present a surface or depth label.</summary>
public static class PhysicalLocationStatus
{
    public static string Describe(GameSession session,PhysicalPlayerView view,double speed,bool grounded,PhysicalGroundState? motionState=null)
    {
        var size=session.Config.SegmentSizeTiles;
        if(session.Spatial is null||!view.Position.IsValid)return string.Empty;
        var bodies=session.Spatial.FindAllSphereRegions();
        var closest=bodies.Select(body=>
        {
            var center=SpatialCoordinateMath.FromSegmentUnits(body.Sphere.CenterX,body.Sphere.CenterY,body.Sphere.CenterZ,size);
            var (x,y,z)=SpatialCoordinateMath.RelativeTo(view.Position,center,size);
            var distance=Math.Sqrt(x*x+y*y+z*z);
            return (body.Region,body.Sphere,X:x,Y:y,Z:z,Distance:distance,Altitude:distance-body.Sphere.Radius*size);
        }).OrderBy(b=>b.Region.Id==view.BodyId?0:1).ThenBy(b=>Math.Abs(b.Altitude)).FirstOrDefault();
        if(closest.Region is null)return string.Empty;
        if(view.Context==PhysicalMovementContext.Space)
        {
            var (vx,vy,vz)=view.SpaceVelocityTilesPerSecond;
            return $"Nearest body: {closest.Region.Name}\nSurface distance: {closest.Altitude:F1} tiles\nFlight speed: {Math.Sqrt(vx*vx+vy*vy+vz*vz):F1} tiles/s";
        }
        var movement=motionState switch
        {
            PhysicalGroundState.Climbing=>"Climbing",
            PhysicalGroundState.Jumping=>"Jumping",
            PhysicalGroundState.Falling=>"Falling",
            PhysicalGroundState.SurfaceThrust=>"Ascending/descending",
            _=>grounded?"Grounded":"Unsupported"
        };
        if(view.Context==PhysicalMovementContext.Surface&&closest.Distance>0)
        {
            var lat=Math.Asin(Math.Clamp(closest.Z/closest.Distance,-1,1))*180/Math.PI;
            var lon=Math.Atan2(closest.Y,closest.X)*180/Math.PI;
            return $"{closest.Region.Name}\nLat {lat:F1} | Lon {lon:F1}\nAltitude {closest.Altitude:F2} tiles\nSpeed {speed:F1} tiles/s | {movement}";
        }
        var bodyState=session.GetDigState(closest.Region.Id);
        var dug=bodyState?.DugCount??0;
        var cell=VoxelAddress.FromPosition(view.Position,size);
        var (cx,cy,cz)=cell.ToAbsolute(size);
        var atEntrance=bodyState is not null&&VoxelTypeClassifier.Classify(bodyState,cx,cy,cz)==VoxelTileType.JunctionEntrance;
        return $"{closest.Region.Name}\nDepth {Math.Max(0,-closest.Altitude):F1} tiles | Dug {dug}\nSpeed {speed:F1} tiles/s | {movement}"+
            (atEntrance?"\nDungeon entrance: follow the shaft to the surface.":"");
    }
}
