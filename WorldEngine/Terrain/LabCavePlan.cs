using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Metre-scale diagnostic cave with a walkable inclined entrance, two rooms and a shaft.
/// Every void is an ordinary ordered CSG edit; no separate dungeon geometry authority.</summary>
public static class LabCavePlan
{
    public static IReadOnlyList<Excavation> Create(LocalPlanetFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        var basis=BrushBasis.FromFrame(frame);
        // Centre line rises 8 m over 24 m toward positive Z.
        var angle=Math.Atan2(8,24);
        var rampBasis=new BrushBasis(frame.East,
            frame.Up*Math.Cos(angle)-frame.North*Math.Sin(angle),
            frame.North*Math.Cos(angle)+frame.Up*Math.Sin(angle));
        Excavation Box(Vector3D p,Vector3D half,BrushBasis axes)=>
            new(Guid.NewGuid(),EditKind.Remove,BrushKind.Box,frame.ToWorld(p),half,axes);
        return [
            Box(new(0,-1.5,2),new(2,1.75,Math.Sqrt(24*24+8*8)/2),rampBasis),
            Box(new(0,-5.5,-12),new(3.5,1.75,4.5),basis),
            Box(new(4,-5.5,-12),new(3,1.75,1.8),basis),
            Box(new(9,-5.5,-12),new(3.5,1.75,4.5),basis),
            new(Guid.NewGuid(),EditKind.Remove,BrushKind.Capsule,frame.ToWorld(new(9,-1,-12)),
                new(1.5,5,1.5),basis)
        ];
    }
}
