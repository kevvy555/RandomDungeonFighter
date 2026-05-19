using Microsoft.Xna.Framework;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Swing;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using RandomDungeonFighter.GraphicsEngine.Services.Mining;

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
    public void ResolveErosionSide_FromTileCenter_DefaultsToSouth()
    {
        // Weapon OBB contacts store tile-centre impact coords; using those as the erosion
        // source zeroes the direction vector and always picks South.
        var side = MiningSwingHandler.ResolveErosionSide(10.5f, 10.5f, voxelAbsX: 10, voxelAbsY: 10);
        Assert.That(side, Is.EqualTo(VoxelErosionSide.South));
    }

    [Test]
    public void ComputeChunkScatterPosition_PlacesOnWalkableFloorWithinRadius()
    {
        var digState = new CelestialBodyState();
        const long absZ = 5;
        for (var y = 8; y <= 12; y++)
        for (var x = 8; x <= 12; x++)
            digState.SetDug(x, y, absZ);

        const float playerAbsX = 10.5f;
        const float playerAbsY = 10.5f;
        var rng = new System.Random(12345);
        var point = MiningSwingHandler.ComputeChunkScatterPosition(
            rng, playerAbsX, playerAbsY, absZ, digState);

        var tileX = (long)Math.Floor(point.X);
        var tileY = (long)Math.Floor(point.Y);
        Assert.That(MiningSwingHandler.IsWalkableFloorTile(digState, tileX, tileY, absZ), Is.True);

        var dx = point.X - playerAbsX;
        var dy = point.Y - playerAbsY;
        var distSq = dx * dx + dy * dy;
        var maxRadius = MiningSwingHandler.ChunkScatterMaxRadiusTiles + 1e-4f;
        Assert.That(distSq, Is.LessThanOrEqualTo(maxRadius * maxRadius));
    }

    [Test]
    public void ComputeChunkScatterPosition_NeverLandsOnWallTiles()
    {
        var digState = new CelestialBodyState();
        const long absZ = 0;
        digState.SetDug(5, 5, absZ);
        digState.SetDug(6, 5, absZ);
        digState.SetDug(5, 6, absZ);
        digState.SetDug(6, 6, absZ);

        const float playerAbsX = 5.5f;
        const float playerAbsY = 5.5f;
        var rng = new System.Random(777);
        for (var i = 0; i < 200; i++)
        {
            var point = MiningSwingHandler.ComputeChunkScatterPosition(
                rng, playerAbsX, playerAbsY, absZ, digState);
            var tileX = (long)Math.Floor(point.X);
            var tileY = (long)Math.Floor(point.Y);
            Assert.That(MiningSwingHandler.IsWalkableFloorTile(digState, tileX, tileY, absZ), Is.True);

            var dx = point.X - playerAbsX;
            var dy = point.Y - playerAbsY;
            var maxRadius = MiningSwingHandler.ChunkScatterMaxRadiusTiles + 1e-4f;
            Assert.That(dx * dx + dy * dy, Is.LessThanOrEqualTo(maxRadius * maxRadius));
        }
    }

    [Test]
    public void ComputeChunkScatterPosition_FallsBackToPlayerTileCenter()
    {
        var digState = new CelestialBodyState();
        const long absZ = 2;
        digState.SetDug(4, 7, absZ);

        const float playerAbsX = 4.3f;
        const float playerAbsY = 7.6f;
        var point = MiningSwingHandler.ComputeChunkScatterPosition(
            new System.Random(42),
            playerAbsX,
            playerAbsY,
            absZ,
            digState,
            maxAttemptsOverride: 0);

        Assert.That(point.X, Is.EqualTo(4.5f).Within(0.11f));
        Assert.That(point.Y, Is.EqualTo(7.5f).Within(0.11f));
        Assert.That(MiningSwingHandler.IsWalkableFloorTile(digState, 4, 7, absZ), Is.True);
    }

    [Test]
    public void ComputeChunkScatterPosition_NoWalkableAtAll_FallsBackToPlayerPosition()
    {
        var digState = new CelestialBodyState();
        var point = MiningSwingHandler.ComputeChunkScatterPosition(
            new System.Random(1),
            playerAbsX: 3.2f,
            playerAbsY: 7.8f,
            absZ: 0,
            digState);

        Assert.That(point.X, Is.EqualTo(3.2f).Within(1e-5f));
        Assert.That(point.Y, Is.EqualTo(7.8f).Within(1e-5f));
    }

    [Test]
    public void BuildErosionDeltaForTest_LargerRemovedVolume_AddsMorePixels()
    {
        const int maskSize = 64;
        const double quantum = 0.000125;
        var smallRequest = new ErosionOperationRequest(
            AbsX: 0,
            AbsY: 0,
            AbsZ: 0,
            RemovedVolume: quantum,
            Face: ErosionFace.Horizontal8,
            Mode: ErosionOperationMode.FrontierBiased,
            MaxStamps: 16,
            Reverse: false,
            DirectionX: -1f,
            DirectionY: 0f);
        var largeRequest = smallRequest with { RemovedVolume = quantum * 2.0 };

        var smallDelta = MiningSwingHandler.BuildErosionDeltaForTest(smallRequest, existing: null, maskSize, quantum, randomSeed: 42);
        var largeDelta = MiningSwingHandler.BuildErosionDeltaForTest(largeRequest, existing: null, maskSize, quantum, randomSeed: 42);

        var smallCount = CountRemovedPixels(smallDelta, maskSize);
        var largeCount = CountRemovedPixels(largeDelta, maskSize);
        Assert.That(largeCount, Is.GreaterThan(smallCount));
    }

    private static int CountRemovedPixels(byte[] deltaBits, int maskSize)
    {
        var count = 0;
        for (var y = 0; y < maskSize; y++)
        for (var x = 0; x < maskSize; x++)
        {
            if (VoxelErosionState.IsRemoved(deltaBits, maskSize, x, y))
                count++;
        }

        return count;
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

    [TestCase(PlayerSwingKind.MiningAngled, AttackId.MiningAngled)]
    [TestCase(PlayerSwingKind.MiningOverhead, AttackId.MiningOverhead)]
    public void ResolveMiningAttackId_UsesSelectedSwingKind(PlayerSwingKind selected, AttackId expected) =>
        Assert.That(MiningSwingHandler.ResolveMiningAttackId(selected), Is.EqualTo(expected));

    [Test]
    public void ResolveMiningAttackId_RepeatedCallsWithSameSelection_ReturnSameAttackId()
    {
        Assert.That(
            MiningSwingHandler.ResolveMiningAttackId(PlayerSwingKind.MiningOverhead),
            Is.EqualTo(MiningSwingHandler.ResolveMiningAttackId(PlayerSwingKind.MiningOverhead)));
    }

    [Test]
    public void MiningSwingWallStop_ComputeWeaponLengthScale_GrowsWithSwingProgress()
    {
        var early = MiningSwingWallStop.ComputeWeaponLengthScaleForSwingContact(
            AttackId.MiningAngled, normalizedSwingTime01: 0.2f, liveForeshorteningScale: 0.3f);
        var late = MiningSwingWallStop.ComputeWeaponLengthScaleForSwingContact(
            AttackId.MiningAngled, normalizedSwingTime01: 0.7f, liveForeshorteningScale: 0.3f);
        Assert.That(late, Is.GreaterThan(early));
    }

    [Test]
    public void MiningSwingWallStop_ComputeWeaponLengthScale_DoesNotShrinkBelowProgressReachWhenLiveIsSmall()
    {
        var scale = MiningSwingWallStop.ComputeWeaponLengthScaleForSwingContact(
            AttackId.MiningAngled, normalizedSwingTime01: 0.55f, liveForeshorteningScale: 0.15f);
        Assert.That(scale, Is.GreaterThan(0.4f));
    }

    [Test]
    public void ResolveWeaponTileContactsForTest_StopsAtFirstImpactWave()
    {
        var part = EntityId.New();
        var hitboxes = new[]
        {
            new MeleeWeaponPartHitbox(
                PartId: part,
                CenterX: 10.5f,
                CenterY: 10.5f,
                HalfWidth: 0.45f,
                HalfDepth: 0.25f,
                RotationRadians: 0f,
                ImpactScore: 1f)
        };
        var finishing = new HashSet<EntityId> { part };
        var structural = new HashSet<EntityId>();

        var contacts = MiningSwingHandler.ResolveWeaponTileContactsForTest(
            hitboxes,
            forward: new Vector2(1f, 0f),
            isBlockingTile: (x, y) => (x == 10 || x == 11) && y == 10,
            finishingParts: finishing,
            structuralParts: structural);

        Assert.That(contacts.Count, Is.GreaterThan(0));
        Assert.That(contacts.All(c => c.TileY == 10), Is.True);
        Assert.That(contacts.All(c => c.TileX == 10 || c.TileX == 11), Is.True);
    }

    [Test]
    public void SelectPreferredCollidingPartForTest_PrefersFinishingThenStructural()
    {
        var finishingPart = EntityId.New();
        var structuralPart = EntityId.New();

        var pickedFinishing = MiningSwingHandler.SelectPreferredCollidingPartForTest(
            new List<(EntityId PartId, long TileX, long TileY, bool IsFinishing, bool IsStructural, float ProjectedDistance)>
            {
                (structuralPart, 10, 10, false, true, 0.10f),
                (finishingPart, 10, 10, true, false, 0.12f)
            });
        Assert.That(pickedFinishing.PartId, Is.EqualTo(finishingPart));
        Assert.That(pickedFinishing.IsFinishing, Is.True);

        var pickedStructural = MiningSwingHandler.SelectPreferredCollidingPartForTest(
            new List<(EntityId PartId, long TileX, long TileY, bool IsFinishing, bool IsStructural, float ProjectedDistance)>
            {
                (structuralPart, 10, 10, false, true, 0.10f)
            });
        Assert.That(pickedStructural.PartId, Is.EqualTo(structuralPart));
        Assert.That(pickedStructural.IsFinishing, Is.False);
    }

    /// <summary>
    /// Verifies that underground mining contact detection uses the weapon OBBs and player facing
    /// direction only — no hover tile is required. This is the core of the fix that allows the
    /// player to mine tiles by swinging in their facing direction rather than needing the mouse
    /// cursor positioned over a tile that may now be behind a collision wall.
    /// </summary>
    [Test]
    public void ResolveWeaponTileContactsForTest_UndergroundObbPath_FindsTilesWithoutHoverTile()
    {
        // Arrange: a weapon part OBB positioned directly in front of the player along the +X axis.
        // The player faces right (forward = (1, 0)); the hitbox straddles the tile at (12, 10).
        var part = EntityId.New();
        var hitboxes = new[]
        {
            new MeleeWeaponPartHitbox(
                PartId: part,
                CenterX: 12.5f,   // centre of tile (12, 10) in world tile space
                CenterY: 10.5f,
                HalfWidth: 0.45f,
                HalfDepth: 0.25f,
                RotationRadians: 0f,
                ImpactScore: 1f)
        };
        var finishing = new HashSet<EntityId> { part };
        var structural = new HashSet<EntityId>();

        // Act: resolve contacts — no hover tile input required by this path.
        var contacts = MiningSwingHandler.ResolveWeaponTileContactsForTest(
            hitboxes,
            forward: new Vector2(1f, 0f),
            isBlockingTile: (x, y) => x == 12 && y == 10,
            finishingParts: finishing,
            structuralParts: structural);

        // Assert: the tile was found purely from the OBB geometry, no cursor input involved.
        Assert.That(contacts.Count, Is.GreaterThan(0), "Expected OBB to detect the solid tile directly in front of the player.");
        Assert.That(contacts.Any(c => c.TileX == 12 && c.TileY == 10), Is.True, "Tile (12, 10) should appear in contacts.");
        Assert.That(contacts.All(c => c.IsFinishing), Is.True, "All contacts should be tagged as finishing part.");
    }

    /// <summary>
    /// Verifies that the OBB contact path correctly returns no contacts when no solid tiles
    /// intersect the weapon hitbox, confirming the swing plays without error and simply misses.
    /// </summary>
    [Test]
    public void ResolveWeaponTileContactsForTest_UndergroundObbPath_ReturnsEmptyWhenNoTileHit()
    {
        var part = EntityId.New();
        var hitboxes = new[]
        {
            new MeleeWeaponPartHitbox(
                PartId: part,
                CenterX: 12.5f,
                CenterY: 10.5f,
                HalfWidth: 0.45f,
                HalfDepth: 0.25f,
                RotationRadians: 0f,
                ImpactScore: 1f)
        };
        var finishing = new HashSet<EntityId> { part };
        var structural = new HashSet<EntityId>();

        // All tiles are open (no wall) — swing misses cleanly.
        var contacts = MiningSwingHandler.ResolveWeaponTileContactsForTest(
            hitboxes,
            forward: new Vector2(1f, 0f),
            isBlockingTile: (_, _) => false,
            finishingParts: finishing,
            structuralParts: structural);

        Assert.That(contacts.Count, Is.EqualTo(0), "No contacts expected when no tiles block the hitbox.");
    }
}
