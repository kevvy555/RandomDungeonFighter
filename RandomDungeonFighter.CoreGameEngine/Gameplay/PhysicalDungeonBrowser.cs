using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public readonly record struct PhysicalDungeonId(Guid BodyId,int DungeonIndex);

public sealed record PhysicalDungeonSummary(PhysicalDungeonId Id,string BodyName,string Name,
    int Difficulty,int LevelCount,int RoomCount,string Objective,ObjectiveState State,
    string? BossName,double BossStrength,SpatialCoordinate? SurfaceEntry,bool IsCompleted);

/// <summary>Read-only browser projection of the body-local scenario and generated entrance.
/// No position mutation, reward grant or independent objective state.</summary>
public static class PhysicalDungeonBrowser
{
    public static IReadOnlyList<PhysicalDungeonSummary> List(GameSession session)
    {
        ArgumentNullException.ThrowIfNull(session);
        var names=session.Spatial?.FindAllSphereRegions().ToDictionary(x=>x.Region.Id,x=>x.Region.Name)
            ??new Dictionary<Guid,string>();
        return session.SphereDigStates.OrderBy(x=>names.GetValueOrDefault(x.Key,"Unknown body"))
            .ThenBy(x=>x.Key).SelectMany(x=>ForBody(x.Key,
                names.GetValueOrDefault(x.Key,"Unknown body"),x.Value,session.Config.SegmentSizeTiles)).ToArray();
    }

    public static IReadOnlyList<PhysicalDungeonSummary> ForBody(Guid bodyId,string name,
        CelestialBodyState body,int size)
    {
        if(body.DungeonLayout is not { } layout)return [];
        return layout.Dungeons.OrderBy(x=>x.Index).Select(d=>
        {
            body.DungeonScenarios.TryGetValue(d.Index,out var scenario);
            return new PhysicalDungeonSummary(new(bodyId,d.Index),name,
                scenario?.DungeonName??$"Dungeon {d.Index}",scenario?.Difficulty??0,
                d.LevelCount,d.RoomCount,scenario?.Objective.DisplayText??"No objective",
                scenario?.Objective.State??ObjectiveState.NotStarted,scenario?.BossName,
                scenario?.BossStrength??0,ResolveEntrance(body,d.Index,size),scenario?.IsCompleted??false);
        }).ToArray();
    }

    public static SpatialCoordinate? ResolveEntrance(CelestialBodyState body,int index,int size)
    {
        if(body.GetDungeonEntrance(index) is not { } entrance||
           !body.IsDug(entrance.X,entrance.Y,entrance.Z))return null;
        foreach(var entry in body.SurfaceEntryPositions)
            if(entry.DungeonIndex==index)
                return VoxelAddress.FromAbsolute(entry.AbsX,entry.AbsY,entry.AbsZ,size).Center;
        return null;
    }

    public static (double X,double Y,double Z,double Distance)? GetDirection(GameSession session,
        PhysicalDungeonId target,SpatialCoordinate from)
    {
        if(!from.IsValid||session.GetDigState(target.BodyId) is not { } body||
           ResolveEntrance(body,target.DungeonIndex,session.Config.SegmentSizeTiles) is not { } entry)
            return null;
        var (x,y,z)=SpatialCoordinateMath.RelativeTo(entry,from,session.Config.SegmentSizeTiles);
        return (x,y,z,Math.Sqrt(x*x+y*y+z*z));
    }
}
