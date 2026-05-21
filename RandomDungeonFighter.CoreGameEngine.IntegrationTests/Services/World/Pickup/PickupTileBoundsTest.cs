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

    [Test]
    public void IsPlayerWithinCorpseLootRange_allows_adjacent_including_diagonal()
    {
        Assert.That(PickupTileBounds.IsPlayerWithinCorpseLootRange(5f, 5f, 6f, 6f, 0, 0, 64), Is.True);
        Assert.That(PickupTileBounds.IsPlayerWithinCorpseLootRange(5f, 5f, 6f, 5f, 0, 0, 64), Is.True);
    }

    [Test]
    public void IsPlayerWithinCorpseLootRange_rejects_two_tiles_away()
    {
        Assert.That(PickupTileBounds.IsPlayerWithinCorpseLootRange(5f, 5f, 7f, 5f, 0, 0, 64), Is.False);
        Assert.That(PickupTileBounds.IsPlayerWithinCorpseLootRange(5f, 5f, 5f, 7f, 0, 0, 64), Is.False);
    }

    [Test]
    public void IsPlayerWithinCorpseLootRange_compares_world_corpse_to_segment_local_player()
    {
        const int segSize = 64;
        // Player at segment (1,0) local (5,5) -> world (69,5); corpse uses same world space as monsters.
        Assert.That(
            PickupTileBounds.IsPlayerWithinCorpseLootRange(5f, 5f, 69f, 5f, 1, 0, segSize),
            Is.True);
        Assert.That(
            PickupTileBounds.IsPlayerWithinCorpseLootRange(5f, 5f, 71f, 5f, 1, 0, segSize),
            Is.False);
    }

    [Test]
    public void CorpseViewLocalPosition_matches_renderer_formula()
    {
        var (x, y) = PickupTileBounds.CorpseViewLocalPosition(35f, 20f, 1, 0, 64);
        Assert.That(x, Is.EqualTo(35f - 64f).Within(1e-5f));
        Assert.That(y, Is.EqualTo(20f));
    }
}
