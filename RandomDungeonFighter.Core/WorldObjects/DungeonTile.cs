using RandomDungeonFighter.Application.DungeonGen;

namespace RandomDungeonFighter.Core.WorldObjects;

public sealed class DungeonTile : WorldObjectBase
{
    public int GridX { get; set; }
    public int GridY { get; set; }
    public TileType TileType { get; set; }
    public bool IsWalkable { get; set; }
    public bool IsOpen { get; set; }
}
