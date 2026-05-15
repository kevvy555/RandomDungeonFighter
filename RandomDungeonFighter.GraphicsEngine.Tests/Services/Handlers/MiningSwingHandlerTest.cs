using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Handlers;

[TestFixture]
public sealed class MiningSwingHandlerTest
{
    [TestCase(10.0f, 9.0f, VoxelErosionSide.North)]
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
            VoxelErosionState.SetRemoved(existing.MaskBits, size, 1, y);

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

        Assert.That(AllRemovedPixelsAreFrontier(delta, existing, size), Is.True);
    }

    [Test]
    public void RestoreErosionMask_ClearsBitsAndUpdatesCounters()
    {
        var geometry = new VoxelGeometryState();
        const int size = 8;
        var add = new byte[VoxelErosionState.PackedByteCount(size, size)];
        VoxelErosionState.SetRemoved(add, size, 1, 1);
        VoxelErosionState.SetRemoved(add, size, 6, 5);

        var addResult = geometry.ApplyErosionMask(10, 20, 30, size, size, add);
        Assert.That(addResult.Changed, Is.True);
        Assert.That(addResult.DeltaPixels, Is.EqualTo(2));
        Assert.That(geometry.TryGetErosionState(10, 20, 30, out var afterAdd), Is.True);
        Assert.That(afterAdd.RemovedPixelCount, Is.EqualTo(2));

        var restore = new byte[VoxelErosionState.PackedByteCount(size, size)];
        VoxelErosionState.SetRemoved(restore, size, 1, 1);
        var restoreResult = geometry.RestoreErosionMask(10, 20, 30, size, size, restore);

        Assert.That(restoreResult.Changed, Is.True);
        Assert.That(restoreResult.DeltaPixels, Is.EqualTo(1));
        Assert.That(geometry.TryGetErosionState(10, 20, 30, out var afterRestore), Is.True);
        Assert.That(afterRestore.RemovedPixelCount, Is.EqualTo(1));
        Assert.That(VoxelErosionState.IsRemoved(afterRestore.MaskBits, size, 1, 1), Is.False);
        Assert.That(VoxelErosionState.IsRemoved(afterRestore.MaskBits, size, 6, 5), Is.True);
    }

    [Test]
    public void SampleMiningContactsForTest_StopsAtFirstBlockingTilePerRay()
    {
        var hits = MiningSwingHandler.SampleMiningContactsForTest(
            originX: 10.5f,
            originY: 10.5f,
            forward: new Vector2(1f, 0f),
            reachTiles: 4f,
            rayCountOverride: 1,
            isBlocking: (x, y) => (x == 12 || x == 13) && y == 10);

        Assert.That(hits.Count, Is.EqualTo(1));
        Assert.That(hits[0].AbsX, Is.EqualTo(12));
        Assert.That(hits[0].AbsY, Is.EqualTo(10));
    }

    [Test]
    public void SampleMiningContactsForTest_SeamCanHitTwoAdjacentTiles()
    {
        var hits = MiningSwingHandler.SampleMiningContactsForTest(
            originX: 10.5f,
            originY: 10.5f,
            forward: new Vector2(1f, 0f),
            reachTiles: 4f,
            rayCountOverride: 9,
            isBlocking: (x, y) => x == 12 && (y == 10 || y == 11));

        Assert.That(hits.Count, Is.EqualTo(2));
        Assert.That(hits.Exists(h => h.AbsX == 12 && h.AbsY == 10), Is.True);
        Assert.That(hits.Exists(h => h.AbsX == 12 && h.AbsY == 11), Is.True);
    }

    [Test]
    public void ComputeAdaptiveRayCountForTest_IncreasesWithReach()
    {
        var small = MiningSwingHandler.ComputeAdaptiveRayCountForTest(1.0f);
        var medium = MiningSwingHandler.ComputeAdaptiveRayCountForTest(2.0f);
        var large = MiningSwingHandler.ComputeAdaptiveRayCountForTest(4.5f);

        Assert.That(medium, Is.GreaterThan(small));
        Assert.That(large, Is.GreaterThan(medium));
    }

    [Test]
    public void SampleMiningContactsForTest_IsDeterministicallyOrdered()
    {
        var first = MiningSwingHandler.SampleMiningContactsForTest(
            originX: 20.5f,
            originY: 20.5f,
            forward: new Vector2(1f, 0f),
            reachTiles: 4f,
            rayCountOverride: 9,
            isBlocking: (x, y) => (x == 22 && (y == 20 || y == 21)) || (x == 23 && y == 20));
        var second = MiningSwingHandler.SampleMiningContactsForTest(
            originX: 20.5f,
            originY: 20.5f,
            forward: new Vector2(1f, 0f),
            reachTiles: 4f,
            rayCountOverride: 9,
            isBlocking: (x, y) => (x == 22 && (y == 20 || y == 21)) || (x == 23 && y == 20));

        Assert.That(first.Count, Is.EqualTo(second.Count));
        for (var i = 0; i < first.Count; i++)
        {
            Assert.That(first[i].AbsX, Is.EqualTo(second[i].AbsX));
            Assert.That(first[i].AbsY, Is.EqualTo(second[i].AbsY));
            Assert.That(first[i].HitCount, Is.EqualTo(second[i].HitCount));
        }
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

    private static bool AllRemovedPixelsAreFrontier(byte[] deltaBits, VoxelErosionState existing, int size)
    {
        for (var y = 0; y < size; y++)
        for (var x = 0; x < size; x++)
        {
            if (!VoxelErosionState.IsRemoved(deltaBits, size, x, y))
                continue;
            if (!IsFrontier(x, y, existing, size))
                return false;
        }

        return true;
    }

    private static bool IsFrontier(int x, int y, VoxelErosionState existing, int size)
    {
        if (VoxelErosionState.IsRemoved(existing.MaskBits, size, x, y))
            return false;

        for (var oy = -1; oy <= 1; oy++)
        for (var ox = -1; ox <= 1; ox++)
        {
            if (ox == 0 && oy == 0)
                continue;

            var nx = x + ox;
            var ny = y + oy;
            if (nx < 0 || ny < 0 || nx >= size || ny >= size)
                return true;
            if (VoxelErosionState.IsRemoved(existing.MaskBits, size, nx, ny))
                return true;
        }

        return false;
    }
}
