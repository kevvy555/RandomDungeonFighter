namespace RandomDungeonFighter.CoreGameEngine.World.Generation;

/// <summary>
/// The side of the voxel where mining impact occurs.
/// </summary>
public enum VoxelErosionSide : byte
{
    North = 0,
    East = 1,
    South = 2,
    West = 3
}

/// <summary>
/// Serializable erosion state for one voxel.
/// Tracks deterministic visual progression and directional hit accumulation.
/// </summary>
public sealed class VoxelErosionState
{
    public int Seed { get; set; }
    public int ChipSteps { get; set; }
    public int NorthHits { get; set; }
    public int EastHits { get; set; }
    public int SouthHits { get; set; }
    public int WestHits { get; set; }
    public int Revision { get; set; }
}
