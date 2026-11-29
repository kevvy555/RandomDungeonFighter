using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Monsters;

/// <summary>Explicit conversion of newly spawned legacy entities into the physical world.
/// Existing ambiguous saved dungeon identities are not guessed or overwritten.</summary>
public static class PhysicalMonsterCoordinates
{
    public static bool TryConvert(MonsterInstance monster,SphereDungeonLayout layout,WorldVolumeQueries world)
    {
        if(monster.UsesPhysicalPosition)return true;
        var levels=layout.Levels.Where(l=>l.Index==monster.DepthLevel&&l.DungeonIndex==monster.DungeonIndex).ToArray();
        if(levels.Length!=1||!float.IsFinite(monster.X)||!float.IsFinite(monster.Y))return false;
        var level=levels[0];
        var x=(long)Math.Floor(monster.X);var y=(long)Math.Floor(monster.Y);
        var cell=VoxelAddress.FromAbsolute(x,y,level.AbsZ,world.SegmentSize);
        var position=SpatialCoordinateMath.Translate(cell.Center,world.SegmentSize,
            monster.X-x-.5,monster.Y-y-.5,0);
        var radius=monster.CollisionRadius>0?Math.Min(monster.CollisionRadius,.49f):.35f;
        if(world.GetKind(cell)!=SegmentTileKind.Open||
            !new TerrainMotionSolver(world).CanOccupy(position,radius))return false;
        monster.SetPhysicalLocation(position,level.Index,level.DungeonIndex,world.SegmentSize);
        return true;
    }
}
