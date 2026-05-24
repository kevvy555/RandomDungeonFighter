using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.GraphicsEngine.Rendering.Items;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Items;

[TestFixture]
public sealed class ItemPartDrawerPolicyTest
{
    [TestCase(PartCategory.Structural, 100, 120, 180)]
    [TestCase(PartCategory.Finishing, 180, 100, 100)]
    [TestCase(PartCategory.Augment, 100, 180, 120)]
    public void GetCategoryFallbackColor_MatchesCategory(PartCategory category, byte r, byte g, byte b)
    {
        var color = ItemPartDrawerPolicy.GetCategoryFallbackColor(category);
        Assert.That(color, Is.EqualTo(new Color(r, g, b)));
    }
}
