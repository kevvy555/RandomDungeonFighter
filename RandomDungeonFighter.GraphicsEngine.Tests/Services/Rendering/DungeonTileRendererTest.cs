using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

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

    [Test]
    public void BuildErosionAlphaMask_matches_draw_policy_empty_state()
    {
        var state = new VoxelErosionState { Width = 4, Height = 4, MaskBits = Array.Empty<byte>() };
        var fromRenderer = DungeonTileRenderer.BuildErosionAlphaMask(4, state);
        Assert.That(fromRenderer, Has.Length.EqualTo(16));
        Assert.That(fromRenderer.All(b => b == 255), Is.True);
    }

    [Test]
    public void JunctionConnectedSides_delegates_to_draw_policy()
    {
        Assert.That(
            DungeonTileRenderer.JunctionConnectedSides(VoxelTileType.JunctionDeadEnd, 2),
            Is.EqualTo(DungeonTileDrawPolicy.JunctionConnectedSides(VoxelTileType.JunctionDeadEnd, 2)));
    }
}
