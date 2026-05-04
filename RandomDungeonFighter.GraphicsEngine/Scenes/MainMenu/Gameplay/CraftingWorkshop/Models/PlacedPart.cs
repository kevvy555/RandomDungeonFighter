using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop.Models
{
    /// <summary>
    /// Represents a part placed on the assembly canvas
    /// </summary>
    public sealed class PlacedPart
    {
        public EntityId Id { get; set; }
        public PartAuthoringDefinition Definition { get; set; } = null!;
        public Vector2 Position { get; set; }
        public float Rotation { get; set; }
        public float Scale { get; set; } = 1.0f;
        public List<AnchorPoint> Anchors { get; set; } = new();
        public MaterialDef? AssignedMaterial { get; set; }
    }

    /// <summary>
    /// Represents an anchor point on a part for connecting to other parts
    /// </summary>
    public sealed class AnchorPoint
    {
        public AnchorType Type { get; set; }
        public Vector2 LocalPosition { get; set; }
        public EntityId? ConnectedToPartId { get; set; }
        public int? ConnectedToAnchorIndex { get; set; }
    }

    /// <summary>
    /// Type of anchor point
    /// </summary>
    public enum AnchorType
    {
        Major,      // For connecting structural to finishing parts
        Augment     // For connecting augment parts
    }
}
