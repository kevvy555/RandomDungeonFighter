using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.Desktop.Screens
{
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
