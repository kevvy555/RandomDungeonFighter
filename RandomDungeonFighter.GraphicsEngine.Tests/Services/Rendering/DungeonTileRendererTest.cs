using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class DungeonTileRendererTest
{
    [Test]
    public void BuildErosionAlphaMask_MapsPackedMaskBitsToBinaryAlpha()
    {
        var state = new VoxelErosionState
        {
            Width = 8,
            Height = 8,
            MaskBits = new byte[VoxelErosionState.PackedByteCount(8, 8)]
        };

        VoxelErosionState.SetRemoved(state.MaskBits, state.Width, 2, 2);
        VoxelErosionState.SetRemoved(state.MaskBits, state.Width, 6, 1);

        var alpha = DungeonTileRenderer.BuildErosionAlphaMask(8, state);

        Assert.That(alpha[2 * 8 + 2], Is.EqualTo((byte)0));
        Assert.That(alpha[1 * 8 + 6], Is.EqualTo((byte)0));
        Assert.That(alpha[0], Is.EqualTo((byte)255));
    }
}
