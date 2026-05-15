using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Handlers;

[TestFixture]
public sealed class MiningSwingHandlerTest
{
    [TestCase(10.5f, 9.0f, VoxelErosionSide.North)]
    [TestCase(11.2f, 9.8f, VoxelErosionSide.NorthEast)]
    [TestCase(12.0f, 10.5f, VoxelErosionSide.East)]
    [TestCase(11.2f, 11.2f, VoxelErosionSide.SouthEast)]
    [TestCase(10.5f, 12.0f, VoxelErosionSide.South)]
    [TestCase(9.8f, 11.2f, VoxelErosionSide.SouthWest)]
    [TestCase(9.0f, 10.5f, VoxelErosionSide.West)]
    [TestCase(9.8f, 9.8f, VoxelErosionSide.NorthWest)]
    public void ResolveErosionSide_UsesEightOctants(float playerAbsX, float playerAbsY, VoxelErosionSide expected)
    {
        var side = MiningSwingHandler.ResolveErosionSide(playerAbsX, playerAbsY, voxelAbsX: 10, voxelAbsY: 10);
        Assert.That(side, Is.EqualTo(expected));
    }

    [Test]
    public void ComputeChunkSpawnPosition_AnchorsInsideMatchingEdgeBand()
    {
        var rng = new System.Random(12345);
        var point = MiningSwingHandler.ComputeChunkSpawnPosition(
            rng,
            playerAbsX: 12.0f,
            playerAbsY: 10.5f,
            voxelAbsX: 10,
            voxelAbsY: 10,
            preferredSide: VoxelErosionSide.East);

        Assert.That(point.X, Is.InRange(10.82f, 11f));
        Assert.That(point.Y, Is.InRange(10f, 11f));
    }

    [Test]
    public void BuildErosionDeltaForTest_FrontierOnly_PicksFromExposedBoundary()
    {
        const int size = 16;
        var existing = new VoxelErosionState
        {
            Width = size,
            Height = size,
            MaskBits = new byte[VoxelErosionState.PackedByteCount(size, size)]
        };

        for (var y = 0; y < size; y++)
            VoxelErosionState.SetRemoved(existing.MaskBits, size, size - 1, y);

        var request = new ErosionOperationRequest(
            AbsX: 0,
            AbsY: 0,
            AbsZ: 0,
            RemovedVolume: 0.000001,
            Mode: ErosionOperationMode.FrontierOnly,
            DirectionX: 1f,
            DirectionY: 0f,
            MaxStamps: 1);

        var singlePixelStamp = new[] { new byte[] { 255 } };
        var delta = MiningSwingHandler.BuildErosionDeltaForTest(
            request,
            existing,
            size,
            quantum: 1.0,
            randomSeed: 42,
            stampMasks: singlePixelStamp,
            stampMaskSize: 1);

        Assert.That(HasAnyRemoved(delta, size, minX: size - 2, maxX: size - 1), Is.True);
        Assert.That(HasAnyRemoved(delta, size, minX: 0, maxX: size - 4), Is.False);
    }

    [Test]
    public void BuildErosionDeltaForTest_InteriorAllowed_CanStartAwayFromEdge()
    {
        const int size = 16;
        var existing = new VoxelErosionState
        {
            Width = size,
            Height = size,
            MaskBits = new byte[VoxelErosionState.PackedByteCount(size, size)]
        };

        for (var i = 0; i < size; i++)
        {
            VoxelErosionState.SetRemoved(existing.MaskBits, size, i, 0);
            VoxelErosionState.SetRemoved(existing.MaskBits, size, i, size - 1);
            VoxelErosionState.SetRemoved(existing.MaskBits, size, 0, i);
            VoxelErosionState.SetRemoved(existing.MaskBits, size, size - 1, i);
        }

        var request = new ErosionOperationRequest(
            AbsX: 0,
            AbsY: 0,
            AbsZ: 0,
            RemovedVolume: 0.000001,
            Mode: ErosionOperationMode.InteriorAllowed,
            MaxStamps: 1);

        var singlePixelStamp = new[] { new byte[] { 255 } };
        var delta = MiningSwingHandler.BuildErosionDeltaForTest(
            request,
            existing,
            size,
            quantum: 1.0,
            randomSeed: 7,
            stampMasks: singlePixelStamp,
            stampMaskSize: 1);

        Assert.That(HasAnyRemoved(delta, size, minX: 1, maxX: size - 2, minY: 1, maxY: size - 2), Is.True);
        Assert.That(HasAnyRemoved(delta, size, minX: 0, maxX: size - 1, minY: 0, maxY: 0), Is.False);
        Assert.That(HasAnyRemoved(delta, size, minX: 0, maxX: size - 1, minY: size - 1, maxY: size - 1), Is.False);
    }

    [Test]
    public void FrontierBiased_RepeatedHits_CanProgressToOppositeSide()
    {
        const int size = 16;
        var geo = new VoxelGeometryState();
        var request = new ErosionOperationRequest(
            AbsX: 1,
            AbsY: 2,
            AbsZ: 3,
            RemovedVolume: 0.000001,
            Mode: ErosionOperationMode.FrontierBiased,
            DirectionX: 1f,
            DirectionY: 0f,
            MaxStamps: 1);

        var singlePixelStamp = new[] { new byte[] { 255 } };
        for (var i = 0; i < 220; i++)
        {
            geo.TryGetErosionState(1, 2, 3, out var existing);
            var delta = MiningSwingHandler.BuildErosionDeltaForTest(
                request,
                existing,
                size,
                quantum: 1.0,
                randomSeed: 1000 + i,
                stampMasks: singlePixelStamp,
                stampMaskSize: 1);

            geo.ApplyErosionMask(1, 2, 3, size, size, delta);
        }

        Assert.That(geo.TryGetErosionState(1, 2, 3, out var finalState), Is.True);
        Assert.That(finalState.RemovedPixelCount, Is.GreaterThan(0));
        Assert.That(HasRemovedInBand(finalState, minX: 0, maxX: 1), Is.True);
    }

    [Test]
    public void FrontierBiased_EarlyHit_StaysOnPlayerSideBand()
    {
        const int size = 16;
        var request = new ErosionOperationRequest(
            AbsX: 1,
            AbsY: 2,
            AbsZ: 3,
            RemovedVolume: 0.000001,
            Mode: ErosionOperationMode.FrontierBiased,
            DirectionX: 1f,
            DirectionY: 0f,
            MaxStamps: 1);

        var singlePixelStamp = new[] { new byte[] { 255 } };
        var delta = MiningSwingHandler.BuildErosionDeltaForTest(
            request,
            existing: null,
            size,
            quantum: 1.0,
            randomSeed: 17,
            stampMasks: singlePixelStamp,
            stampMaskSize: 1);

        Assert.That(HasAnyRemoved(delta, size, minX: size - 3, maxX: size - 1), Is.True);
        Assert.That(HasAnyRemoved(delta, size, minX: 0, maxX: size - 5), Is.False);
    }

    [Test]
    public void RestoreErosionMask_ClearsBitsAndUpdatesCounters()
    {
        var geo = new VoxelGeometryState();
        const int size = 8;
        var add = new byte[VoxelErosionState.PackedByteCount(size, size)];
        VoxelErosionState.SetRemoved(add, size, 1, 1);
        VoxelErosionState.SetRemoved(add, size, 6, 5);

        var addResult = geo.ApplyErosionMask(10, 20, 30, size, size, add);
        Assert.That(addResult.Changed, Is.True);
        Assert.That(addResult.DeltaPixels, Is.EqualTo(2));
        Assert.That(geo.TryGetErosionState(10, 20, 30, out var stateAfterAdd), Is.True);
        Assert.That(stateAfterAdd.RemovedPixelCount, Is.EqualTo(2));

        var restore = new byte[VoxelErosionState.PackedByteCount(size, size)];
        VoxelErosionState.SetRemoved(restore, size, 1, 1);
        var restoreResult = geo.RestoreErosionMask(10, 20, 30, size, size, restore);

        Assert.That(restoreResult.Changed, Is.True);
        Assert.That(restoreResult.DeltaPixels, Is.EqualTo(1));
        Assert.That(geo.TryGetErosionState(10, 20, 30, out var stateAfterRestore), Is.True);
        Assert.That(stateAfterRestore.RemovedPixelCount, Is.EqualTo(1));
        Assert.That(VoxelErosionState.IsRemoved(stateAfterRestore.MaskBits, size, 1, 1), Is.False);
        Assert.That(VoxelErosionState.IsRemoved(stateAfterRestore.MaskBits, size, 6, 5), Is.True);
    }

    private static bool HasAnyRemoved(byte[] bits, int width, int minX, int maxX, int? minY = null, int? maxY = null)
    {
        var y0 = minY ?? 0;
        var y1 = maxY ?? (width - 1);
        for (var y = y0; y <= y1; y++)
        for (var x = minX; x <= maxX; x++)
        {
            if (VoxelErosionState.IsRemoved(bits, width, x, y))
                return true;
        }

        return false;
    }

    private static bool HasRemovedInBand(VoxelErosionState state, int minX, int maxX)
    {
        for (var y = 0; y < state.Height; y++)
        for (var x = minX; x <= maxX; x++)
        {
            if (VoxelErosionState.IsRemoved(state.MaskBits, state.Width, x, y))
                return true;
        }

        return false;
    }
}
