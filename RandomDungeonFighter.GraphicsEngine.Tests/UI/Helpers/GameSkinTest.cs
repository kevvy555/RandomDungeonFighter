using Microsoft.Xna.Framework;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.Tests.UI.Helpers;

[TestFixture]
public sealed class GameSkinTest
{
    [Test]
    public void Default_constructor_sets_shadow_offset()
    {
        var skin = new GameSkin();
        Assert.That(skin.DefaultShadowOffset, Is.EqualTo(new Vector2(3f, 3f)));
    }

    [Test]
    public void Parameterized_constructor_stores_custom_shadow()
    {
        var color = Color.Red;
        var offset = new Vector2(1f, 2f);
        var skin = new GameSkin(color, offset);

        Assert.Multiple(() =>
        {
            Assert.That(skin.DefaultShadowColor, Is.EqualTo(color));
            Assert.That(skin.DefaultShadowOffset, Is.EqualTo(offset));
        });
    }
}
