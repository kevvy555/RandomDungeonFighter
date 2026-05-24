using System;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class CompactArmourRegionDrawableTest
{
    [Test]
    public void Constructor_NullLoader_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _ = new CompactArmourRegionDrawable(null!));
    }

    [Test]
    public void SetPadding_UpdatesEdgeInsets()
    {
        var drawable = new CompactArmourRegionDrawable(_ => null);
        drawable.SetPadding(top: 2f, bottom: 3f, left: 4f, right: 5f);

        Assert.Multiple(() =>
        {
            Assert.That(drawable.TopHeight, Is.EqualTo(2f));
            Assert.That(drawable.BottomHeight, Is.EqualTo(3f));
            Assert.That(drawable.LeftWidth, Is.EqualTo(4f));
            Assert.That(drawable.RightWidth, Is.EqualTo(5f));
        });
    }

    [Test]
    public void SetVisualState_ClampsDamageTintAndBorderPixels()
    {
        var drawable = new CompactArmourRegionDrawable(_ => null);
        drawable.SetVisualState("Images/Items/Armour/Plate", damageTintFraction: 2f, recentlyHit: true, borderPixels: 99);

        drawable.SetVisualState(null, damageTintFraction: -1f, recentlyHit: false, borderPixels: 0);

        Assert.DoesNotThrow(() => drawable.SetVisualState(null, 0.5f, false, 3));
    }
}
