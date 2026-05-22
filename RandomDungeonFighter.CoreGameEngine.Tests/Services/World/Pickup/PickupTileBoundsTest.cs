using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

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
}
