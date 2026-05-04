using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Services.Models;

/// <summary>
/// A part that has broken off a weapon and landed on the dungeon floor.
/// Rendered at its world tile position; right-click to pick up.
/// </summary>
internal sealed class DroppedPart
{
    public ItemPartComponent Part;
    public float WorldX;
    public float WorldY;
    public Texture2D? Texture;
    public int DepthLevel;
    public int DungeonIndex;
    public bool IsActive = true;
}
