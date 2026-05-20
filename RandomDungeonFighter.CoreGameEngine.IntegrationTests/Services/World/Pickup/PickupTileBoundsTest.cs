using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Services.World.Pickup;

[TestFixture]
public sealed class PickupTileBoundsTest
{
    [Test]
    public void ForResourceChunk_half_extent_matches_volume_formula()
    {
        const double volume = 1.0;
        var sideMetres = System.Math.Cbrt(volume);
        var expectedHalf = (float)(0.5 * sideMetres / WorldLayoutConstants.DefinitionMetresPerWorldTile);

        var bounds = PickupTileBounds.ForResourceChunk(0f, 0f, volume);
        Assert.That(bounds.HalfWidth, Is.EqualTo(expectedHalf).Within(1e-5f));
    }

    [Test]
    public void StandardDrop_half_extent_is_quarter_tile()
    {
        var bounds = PickupTileBounds.StandardDropAt(0f, 0f);
        Assert.That(bounds.HalfWidth, Is.EqualTo(PickupTileBounds.StandardDropHalfExtentTiles));
    }

    [Test]
    public void ForPlacedItem_uses_half_extent_tiles()
    {
        const float half = 0.4f;
        var bounds = PickupTileBounds.ForPlacedItem(0f, 0f, half);
        Assert.That(bounds.HalfWidth, Is.EqualTo(half).Within(1e-5f));
    }

    [Test]
    public void ForPlacedItem_clamps_to_min_half_extent()
    {
        var bounds = PickupTileBounds.ForPlacedItem(0f, 0f, 0f);
        Assert.That(bounds.HalfWidth, Is.EqualTo(FloorDropDisplayMetrics.MinHalfExtentTiles));
    }
}
