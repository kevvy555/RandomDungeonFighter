using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Items;

/// <summary>
/// Category fallback colours for <see cref="ItemPartDrawer"/> when no sprite is available.
/// </summary>
internal static class ItemPartDrawerPolicy
{
    public static Color GetCategoryFallbackColor(PartCategory category) =>
        category switch
        {
            PartCategory.Structural => new Color(100, 120, 180),
            PartCategory.Finishing => new Color(180, 100, 100),
            PartCategory.Augment => new Color(100, 180, 120),
            _ => Color.Gray
        };
}
