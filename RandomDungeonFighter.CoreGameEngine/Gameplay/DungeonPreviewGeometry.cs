using RandomDungeonFighter.Application.DungeonGen;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public enum PreviewCellKind { Room,Corridor,Door,Stairs,Shaft,Junction,Excavated }
public readonly record struct PreviewRun(long X,long Y,long Z,int Length,PreviewCellKind Kind);

/// <summary>Lossless horizontal runs of generated physical empty cells. No
/// projection, generation or mutation of live state; all Z levels are retained.</summary>
public static class DungeonPreviewGeometry
{
    public static IReadOnlyList<PreviewRun> Build(DungeonPreviewData.PlanetPreview planet,int size)
    {
        var body=planet.DigState;
        var runs=new List<PreviewRun>();
        foreach(var row in body.DugPositions.GroupBy(p=>(p.Y,p.Z)).OrderBy(g=>g.Key.Z).ThenBy(g=>g.Key.Y))
        {
            PreviewRun? current=null;
            foreach(var p in row.OrderBy(p=>p.X))
            {
                var address=VoxelAddress.FromAbsolute(p.X,p.Y,p.Z,size);
                if(!planet.Shape.ContainsVoxel(address.Segment,size,address.X,address.Y,address.Z))continue;
                var kind=Classify(body,p.X,p.Y,p.Z);
                if(current is { } run&&run.Kind==kind&&run.X+run.Length==p.X)
                    current=run with{Length=checked(run.Length+1)};
                else
                {
                    if(current.HasValue)runs.Add(current.Value);
                    current=new(p.X,p.Y,p.Z,1,kind);
                }
            }
            if(current.HasValue)runs.Add(current.Value);
        }
        return runs;
    }

    private static PreviewCellKind Classify(CelestialBodyState b,long x,long y,long z)
        =>b.IsStairs(x,y,z)?PreviewCellKind.Stairs:b.IsShaft(x,y,z)?PreviewCellKind.Shaft:
          b.IsDoor(x,y,z)?PreviewCellKind.Door:b.IsCorridor(x,y,z)?PreviewCellKind.Corridor:
          b.IsRoom(x,y,z)?PreviewCellKind.Room:b.IsJunction(x,y,z)?PreviewCellKind.Junction:PreviewCellKind.Excavated;
}
