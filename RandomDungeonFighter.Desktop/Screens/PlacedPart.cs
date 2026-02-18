using System.Collections.Generic;
using Microsoft.Xna.Framework;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Represents a part placed on the assembly canvas
    /// </summary>
    public sealed class PlacedPart
    {
        public EntityId Id { get; set; }
        public PartDefStub Definition { get; set; } = null!;
        public Vector2 Position { get; set; }
        public float Rotation { get; set; }
        public float Scale { get; set; } = 1.0f;
        public List<AnchorPoint> Anchors { get; set; } = new();
        public MaterialDef? AssignedMaterial { get; set; }
    }
}
