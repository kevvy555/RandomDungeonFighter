namespace WorldEngine.Terrain;

/// <summary>Pure residency diff: additions and changed intersections are staged,
/// replaced and retired old parts are detached, unchanged parts retain identity.
/// Names are caller-owned stable keys, not authoritative terrain identities.</summary>
public sealed record TerrainPartDelta<T>(IReadOnlyList<T> Stage,IReadOnlyList<T> Retire,IReadOnlyList<T> Retain) where T:notnull
{
    public static TerrainPartDelta<T> Create(IEnumerable<T> oldParts,IEnumerable<T> newParts,Func<T,bool> changed)
    {
        var before=oldParts.ToHashSet();var after=newParts.ToHashSet();
        var stage=after.Where(key=>!before.Contains(key)||changed(key)).ToArray();
        var staged=stage.ToHashSet();
        return new(stage,before.Where(key=>!after.Contains(key)||staged.Contains(key)).ToArray(),
            after.Where(key=>!staged.Contains(key)).ToArray());
    }
}
