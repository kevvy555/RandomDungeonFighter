using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class DungeonTileRendererTest
{
    [Test]
    public void BuildErosionAlphaMask_IsDeterministic_ForSameState()
    {
        var state = new VoxelErosionState
        {
            Seed = 12345,
            ChipSteps = 18,
            NorthHits = 2,
            EastHits = 4,
            SouthHits = 1,
            WestHits = 1,
            Revision = 7
        };

        var a = DungeonTileRenderer.BuildErosionAlphaMask(32, state);
        var b = DungeonTileRenderer.BuildErosionAlphaMask(32, state);

        Assert.That(a, Is.EqualTo(b));
        Assert.That(a.Any(px => px == 0), Is.True, "Mask should carve at least one transparent pixel.");
    }
}
