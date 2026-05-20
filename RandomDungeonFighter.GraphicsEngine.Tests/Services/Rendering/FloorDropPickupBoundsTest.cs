using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class FloorDropPickupBoundsTest
{
    [Test]
    public void StandardDrop_contains_center_not_far_corner()
    {
        var bounds = FloorDropPickupBounds.StandardDropAt(0f, 0f);
        Assert.That(bounds.Contains(0.2f, 0f), Is.True);
        Assert.That(bounds.Contains(0.26f, 0f), Is.False);
    }

    [Test]
    public void Overlapping_placedItem_and_part_both_contain_same_click()
    {
        const float clickX = 10f;
        const float clickY = 10f;
        const float tileSize = 72f;

        var part = FloorDropPickupBounds.StandardDropAt(clickX, clickY);
        var item = FloorDropPickupBounds.ForPlacedItem(clickX, clickY, item: null);

        Assert.That(part.Contains(clickX, clickY), Is.True);
        Assert.That(item.Contains(clickX, clickY), Is.True);
        Assert.That((int)PickupClickTargetKind.PlacedItem, Is.GreaterThan((int)PickupClickTargetKind.DroppedPart));
    }
}
