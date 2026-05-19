using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Services.Models;

/// <summary>
/// A severed body part that has landed on the dungeon floor after flying off a monster.
/// Rendered at its world tile position; right-click to pick up.
/// </summary>
public sealed class DroppedLimb
{
    /// <summary>Links to <see cref="Physical.HeldBodyPart.ObjectId"/> when shown from character inventory.</summary>
    public EntityId? SourceObjectId;

    public BodyPartType PartType;
    public double Mass;
    public float WorldX;
    public float WorldY;
    public int DepthLevel;
    public int DungeonIndex;
    public Texture2D? Texture;
    /// <summary>Draw size in pixels (based on body part mass via log scale).</summary>
    public float DrawSize;
}
