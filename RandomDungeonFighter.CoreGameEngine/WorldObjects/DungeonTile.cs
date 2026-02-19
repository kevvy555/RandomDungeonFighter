using RandomDungeonFighter.Application.DungeonGen;

namespace RandomDungeonFighter.CoreGameEngine.WorldObjects;

public sealed class DungeonTile : WorldObjectBase
{
    public int GridX { get; set; }
    public int GridY { get; set; }
    public int LayerDepth { get; set; }
    public int TileVariant { get; set; } // 0-5, which tile texture variant to use
    public TileType TileType { get; set; }
    public bool IsWalkable { get; set; }
    public bool IsOpen { get; set; }
}
