using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class PickupClickResolverTest
{
    [Test]
    public void Draw_layer_order_placedItem_is_topmost_among_floor_pickups()
    {
        Assert.That((int)PickupClickTargetKind.PlacedItem, Is.EqualTo(6));
        Assert.That((int)PickupClickTargetKind.Corpse, Is.EqualTo(0));
    }
}
