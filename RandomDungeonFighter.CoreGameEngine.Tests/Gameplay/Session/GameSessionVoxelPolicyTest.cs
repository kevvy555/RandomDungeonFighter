using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Session;

[TestFixture]
public sealed class GameSessionVoxelPolicyTest
{
    [Test]
    public void GetVoxelHpFraction_without_dig_state_returns_one()
    {
        var hp = GameSessionVoxelPolicy.GetVoxelHpFraction(null, 1, 2, 3);
        Assert.That(hp, Is.EqualTo(1.0));
    }

    [Test]
    public void ApplyVoxelErosionMask_empty_stamp_returns_false()
    {
        var digState = new CelestialBodyState();
        var result = GameSessionVoxelPolicy.ApplyVoxelErosionMask(digState, 5, 6, 7, 4, 4, Array.Empty<byte>());
        Assert.That(result.Changed, Is.False);
    }

    [Test]
    public void ApplyVoxelErosionMask_on_dug_voxel_returns_false()
    {
        var digState = new CelestialBodyState();
        digState.SetDug(1, 2, 3);
        var stamp = new byte[VoxelErosionState.PackedByteCount(4, 4)];
        VoxelErosionState.SetRemoved(stamp, 4, 0, 0);

        var result = GameSessionVoxelPolicy.ApplyVoxelErosionMask(digState, 1, 2, 3, 4, 4, stamp);
        Assert.That(result.Changed, Is.False);
    }

    [Test]
    public void ApplyVoxelErosionMask_valid_stamp_applies_and_tracks_state()
    {
        var digState = new CelestialBodyState();
        var stamp = new byte[VoxelErosionState.PackedByteCount(8, 8)];
        VoxelErosionState.SetRemoved(stamp, 8, 2, 3);

        var result = GameSessionVoxelPolicy.ApplyVoxelErosionMask(digState, 10, 20, 30, 8, 8, stamp);

        Assert.That(result.Changed, Is.True);
        Assert.That(result.DeltaPixels, Is.GreaterThan(0));
        Assert.That(GameSessionVoxelPolicy.TryGetVoxelErosionState(digState, 10, 20, 30, out var state), Is.True);
        Assert.That(VoxelErosionState.IsRemoved(state.MaskBits, 8, 2, 3), Is.True);
    }

    [Test]
    public void RestoreVoxelErosionMask_restores_removed_pixels()
    {
        var digState = new CelestialBodyState();
        var width = 8;
        var height = 8;
        var stamp = new byte[VoxelErosionState.PackedByteCount(width, height)];
        VoxelErosionState.SetRemoved(stamp, width, 1, 1);
        GameSessionVoxelPolicy.ApplyVoxelErosionMask(digState, 1, 1, 1, width, height, stamp);

        var restore = new byte[VoxelErosionState.PackedByteCount(width, height)];
        VoxelErosionState.SetRemoved(restore, width, 1, 1);
        var result = GameSessionVoxelPolicy.RestoreVoxelErosionMask(digState, 1, 1, 1, width, height, restore);

        Assert.That(result.Changed, Is.True);
        Assert.That(GameSessionVoxelPolicy.TryGetVoxelErosionState(digState, 1, 1, 1, out _), Is.False);
    }

    [Test]
    public void TryGetVoxelErosionState_without_state_returns_false()
    {
        var digState = new CelestialBodyState();
        Assert.That(GameSessionVoxelPolicy.TryGetVoxelErosionState(digState, 0, 0, 0, out _), Is.False);
    }
}
