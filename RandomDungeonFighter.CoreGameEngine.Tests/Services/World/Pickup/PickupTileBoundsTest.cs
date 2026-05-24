using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Services.World.Pickup;

[TestFixture]
public sealed class PickupTileBoundsTest
{
    [Test]
    public void StandardDropAt_contains_center_click()
    {
        var bounds = PickupTileBounds.StandardDropAt(4f, 6f);
        Assert.That(bounds.Contains(4f, 6f), Is.True);
        Assert.That(bounds.Contains(4f + PickupTileBounds.StandardDropHalfExtentTiles + 0.01f, 6f), Is.False);
    }

    [Test]
    public void IsPlayerWithinCorpseLootRange_true_for_adjacent_world_tile()
    {
        const int segSize = 32;
        var ok = PickupTileBounds.IsPlayerWithinCorpseLootRange(
            playerSegmentLocalX: 1f,
            playerSegmentLocalY: 1f,
            corpseWorldTileX: 33f,
            corpseWorldTileY: 1f,
            playerSegmentX: 1,
            playerSegmentY: 0,
            segmentSizeTiles: segSize);

        Assert.That(ok, Is.True);
    }

    [Test]
    public void CorpseViewLocalPosition_offsets_by_player_segment()
    {
        var (x, y) = PickupTileBounds.CorpseViewLocalPosition(
            corpseWorldTileX: 40f,
            corpseWorldTileY: 50f,
            playerSegX: 1,
            playerSegY: 1,
            segmentSizeTiles: 32);

        Assert.Multiple(() =>
        {
            Assert.That(x, Is.EqualTo(8f));
            Assert.That(y, Is.EqualTo(18f));
        });
    }

    [Test]
    public void ForResourceChunk_half_extent_matches_volume_formula()
    {
        const double volume = 1.0;
        var sideMetres = Math.Cbrt(volume);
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
    public void IsPlayerWithinCorpseLootRange_rejects_two_tiles_away()
    {
        Assert.That(PickupTileBounds.IsPlayerWithinCorpseLootRange(5f, 5f, 7f, 5f, 0, 0, 64), Is.False);
        Assert.That(PickupTileBounds.IsPlayerWithinCorpseLootRange(5f, 5f, 5f, 7f, 0, 0, 64), Is.False);
    }
}
