using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Persistence;

[TestFixture]
public sealed class SaveGameSerializerTest
{
    private static GameDefinitionStore CreateDefinitions()
    {
        var dir = Path.Combine(Path.GetTempPath(), "rdf-save-defs-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var libPath = Path.Combine(dir, "part-library.json");
        File.WriteAllText(libPath, "{\"Version\":1,\"Parts\":[]}");
        var partSvc = new StubPartDefinitionService(new PartLibraryStorage(libPath));
        return new GameDefinitionStore(GameDataSeeder.CreateSeedDocument(), partSvc);
    }

    [Test]
    public void SerializeDeserialize_CelestialBodyState_PreservesExactErosionMaskBits()
    {
        var state = new CelestialBodyState();
        var width = 8;
        var height = 8;
        var stamp = new byte[VoxelErosionState.PackedByteCount(width, height)];
        VoxelErosionState.SetRemoved(stamp, width, 1, 2);
        VoxelErosionState.SetRemoved(stamp, width, 6, 5);
        state.ApplyErosionMask(10, 20, 30, width, height, stamp);

        var serializeMethod = typeof(SaveGameSerializer).GetMethod(
            "SerializeCelestialBodyState",
            BindingFlags.NonPublic | BindingFlags.Static);
        var deserializeMethod = typeof(SaveGameSerializer).GetMethod(
            "DeserializeCelestialBodyState",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.That(serializeMethod, Is.Not.Null);
        Assert.That(deserializeMethod, Is.Not.Null);

        var dto = (CelestialBodyStateDto)serializeMethod!.Invoke(null, [state])!;
        var restored = (CelestialBodyState)deserializeMethod!.Invoke(null, [dto, null!])!;

        Assert.That(restored.TryGetErosionState(10, 20, 30, out var erosion), Is.True);
        Assert.That(erosion.Width, Is.EqualTo(width));
        Assert.That(erosion.Height, Is.EqualTo(height));
        Assert.That(erosion.Revision, Is.EqualTo(1));
        Assert.That(erosion.RemovedPixelCount, Is.EqualTo(2));
        Assert.That(VoxelErosionState.IsRemoved(erosion.MaskBits, width, 1, 2), Is.True);
        Assert.That(VoxelErosionState.IsRemoved(erosion.MaskBits, width, 6, 5), Is.True);
        Assert.That(VoxelErosionState.IsRemoved(erosion.MaskBits, width, 0, 0), Is.False);
    }

    [Test]
    public void DeserializeMonster_UsesPrimaryBodyMaterialStructuralStrengthForSurfaceHardness()
    {
        var defs = CreateDefinitions();
        var deserializeMethod = typeof(SaveGameSerializer).GetMethod(
            "DeserializeMonster",
            BindingFlags.NonPublic | BindingFlags.Static);

        Assert.That(deserializeMethod, Is.Not.Null);

        var dto = new MonsterInstanceDto
        {
            Id = Guid.NewGuid(),
            SpeciesId = "orc",
            Strength = 42.0,
            BodyParts = new List<BodyPartDto>
            {
                new()
                {
                    ComponentId = Guid.NewGuid(),
                    MaterialId = "mat_iron",
                    PartType = (int)BodyPartType.Torso,
                    Width = 0.5,
                    Height = 0.8,
                    Depth = 0.3,
                    JointType = (int)JointType.Fixed,
                }
            }
        };

        var monster = (MonsterInstance)deserializeMethod!.Invoke(null, [dto, defs])!;
        var expected = defs.GetMaterial(new DefinitionId("mat_iron")).BaseProps.StructuralStrength;

        Assert.That(monster.BodyMaterialId, Is.EqualTo(new DefinitionId("mat_iron")));
        Assert.That(monster.SurfaceHardness, Is.EqualTo(expected).Within(1e-9));
        Assert.That(monster.SurfaceHardness, Is.Not.EqualTo(dto.Strength));
    }

    [Test]
    public void RoundTrip_PartialVoxelDamage_PreservesMiningProgress()
    {
        var state = new CelestialBodyState();
        state.SetVoxelHp(10, 20, 30, 4.0, 10.0);
        state.SetPendingRemovedVolume(10, 20, 30, 0.002);

        var serializeMethod = typeof(SaveGameSerializer).GetMethod(
            "SerializeCelestialBodyState",
            BindingFlags.NonPublic | BindingFlags.Static);
        var deserializeMethod = typeof(SaveGameSerializer).GetMethod(
            "DeserializeCelestialBodyState",
            BindingFlags.NonPublic | BindingFlags.Static);

        var dto = (CelestialBodyStateDto)serializeMethod!.Invoke(null, [state])!;
        var restored = (CelestialBodyState)deserializeMethod!.Invoke(null, [dto, null!])!;

        Assert.That(restored.TryGetVoxelHp(10, 20, 30, out var hp), Is.True);
        Assert.That(hp.Current, Is.EqualTo(4.0).Within(1e-6));
        Assert.That(hp.Max, Is.EqualTo(10.0).Within(1e-6));
        Assert.That(restored.TryGetPendingRemovedVolume(10, 20, 30, out var pending), Is.True);
        Assert.That(pending, Is.EqualTo(0.002).Within(1e-9));
    }

    [Test]
    public async Task RoundTrip_pipeline_session_preserves_dig_states_and_snapshot()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync(seed: 99123);
        session.LastControllerSnapshot = new ControllerSnapshot
        {
            UndergroundMode = true,
            SurfaceMode = false,
            SurfaceModeChecked = true,
            ZSliceZ = -1.25,
            PlayerX = session.World.Player.X,
            PlayerY = session.World.Player.Y,
        };
        var digCount = session.SphereDigStates.Count;

        var loaded = SaveGameSerializer.FromDocuments(
            SaveGameSerializer.ToSessionDocument(session),
            SaveGameSerializer.ToWorldDocument(session));

        Assert.That(loaded.SphereDigStates.Count, Is.EqualTo(digCount));
        Assert.That(loaded.LastControllerSnapshot!.UndergroundMode, Is.True);
        Assert.That(loaded.ResumedFromSave, Is.True);
    }

    [Test]
    public async Task ToDocument_FromDocument_round_trip_full_pipeline_session()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync(seed: 44201);
        session.LastControllerSnapshot = new ControllerSnapshot
        {
            UndergroundMode = true,
            SurfaceMode = false,
            SurfaceModeChecked = true,
            ZSliceZ = session.World.Player.Position.Segment.SegZ + 0.25,
            PlayerX = 12.5f,
            PlayerY = 18.75f,
            DigEntryTheta = 1.1,
            DigEntryPhi = 0.4,
        };

        var digKey = session.SphereDigStates.Keys.FirstOrDefault();
        if (digKey != Guid.Empty && session.SphereDigStates.TryGetValue(digKey, out var dig))
            dig.SetVoxelHp(20, 30, 0, current: 3, max: 10);

        var doc = SaveGameSerializer.ToDocument(session);
        var restored = SaveGameSerializer.FromDocument(doc, CreateDefinitions());

        Assert.Multiple(() =>
        {
            Assert.That(restored.CharacterId, Is.EqualTo(session.CharacterId));
            Assert.That(restored.SphereDigStates.Count, Is.EqualTo(session.SphereDigStates.Count));
            Assert.That(restored.LastControllerSnapshot!.PlayerX, Is.EqualTo(12.5f).Within(1e-3));
            Assert.That(restored.LastControllerSnapshot.PlayerY, Is.EqualTo(18.75f).Within(1e-3));
            Assert.That(restored.ResumedFromSave, Is.True);
            Assert.That(restored.World.Player.Position.Segment.SegX, Is.EqualTo(session.World.Player.Position.Segment.SegX));
        });
    }

    [Test]
    public async Task ToSessionDocument_ToWorldDocument_FromDocuments_matches_ToDocument_round_trip()
    {
        var session = await GameSessionTestFactory.CreatePipelineSessionAsync(seed: 77889);
        session.LastControllerSnapshot = new ControllerSnapshot { UndergroundMode = true, SurfaceModeChecked = true };

        var fromSplit = SaveGameSerializer.FromDocuments(
            SaveGameSerializer.ToSessionDocument(session),
            SaveGameSerializer.ToWorldDocument(session));
        var fromCombined = SaveGameSerializer.FromDocument(SaveGameSerializer.ToDocument(session));

        Assert.That(fromSplit.SphereDigStates.Count, Is.EqualTo(fromCombined.SphereDigStates.Count));
        Assert.That(fromSplit.LastControllerSnapshot?.UndergroundMode, Is.EqualTo(fromCombined.LastControllerSnapshot?.UndergroundMode));
    }

    [Test]
    public void SerializeDeserialize_SpatialCoordinate_PreservesSegmentAndLocal()
    {
        var coord = new SpatialCoordinate(new SegmentAddress(3, 4, 5), new LocalPosition(0.25f, 0.5f, 0.75f));
        var toDto = GetPrivateStatic("ToSpatialCoordinateDto");
        var fromDto = GetPrivateStatic("FromSpatialCoordinateDto");

        var dto = (SpatialCoordinateDto)toDto!.Invoke(null, [coord])!;
        var restored = (SpatialCoordinate)fromDto!.Invoke(null, [dto])!;

        Assert.Multiple(() =>
        {
            Assert.That(restored.Segment.SegX, Is.EqualTo(3));
            Assert.That(restored.Segment.SegY, Is.EqualTo(4));
            Assert.That(restored.Segment.SegZ, Is.EqualTo(5));
            Assert.That(restored.Local.X, Is.EqualTo(0.25).Within(1e-6));
            Assert.That(restored.Local.Y, Is.EqualTo(0.5).Within(1e-6));
            Assert.That(restored.Local.Z, Is.EqualTo(0.75).Within(1e-6));
        });
    }

    [Test]
    public void SerializeDeserialize_DoorInstance_PreservesSwingAndLockState()
    {
        var doorId = EntityId.New();
        var door = new DoorInstance(doorId)
        {
            StructureId = 42,
            Position = new SpatialCoordinate(new SegmentAddress(10, 20, 30), LocalPosition.Zero),
            Width = 2,
            FaceDirection = CardinalDirection.North,
            HingeSide = DoorHingeSide.RoomSide,
            SwingDirection = DoorSwingDirection.Left,
            IsTwoWaySwing = true,
            MaterialId = new DefinitionId("mat_iron"),
            MaxDurability = 50,
            MaterialSurfaceHardness = 12.5,
        };
        door.State = DoorState.Opening;
        door.IsLocked = true;
        door.CurrentAngleDegrees = 45f;
        door.TargetAngleDegrees = 90f;
        door.Durability = 30f;
        door.LinkedKeyId = EntityId.New();

        var serialize = GetPrivateStatic("SerializeDoor");
        var deserialize = GetPrivateStatic("DeserializeDoor");
        var dto = (DoorInstanceDto)serialize!.Invoke(null, [door])!;
        var restored = (DoorInstance)deserialize!.Invoke(null, [dto])!;

        Assert.Multiple(() =>
        {
            Assert.That(restored.DoorId, Is.EqualTo(doorId));
            Assert.That(restored.StructureId, Is.EqualTo(42));
            Assert.That(restored.AbsX, Is.EqualTo(10));
            Assert.That(restored.Width, Is.EqualTo(2));
            Assert.That(restored.State, Is.EqualTo(DoorState.Opening));
            Assert.That(restored.IsLocked, Is.True);
            Assert.That(restored.CurrentAngleDegrees, Is.EqualTo(45f).Within(1e-3));
            Assert.That(restored.IsTwoWaySwing, Is.True);
            Assert.That(restored.LinkedKeyId, Is.EqualTo(door.LinkedKeyId));
        });
    }

    [Test]
    public void SerializeDeserialize_ResourceChunk_PreservesMassAndPurity()
    {
        var serialize = GetPrivateStatic("SerializeResourceChunk");
        var deserialize = GetPrivateStatic("DeserializeResourceChunk");
        var chunk = new ResourceChunkEntity
        {
            MaterialId = new DefinitionId("mat_iron_ore"),
            Width = 0.2f,
            Height = 0.15f,
            Depth = 0.1f,
            Purity = 0.65,
            Yield = 0.55,
            X = 12.5f,
            Y = 7.25f,
            Z = 3f,
            IsActive = true,
        };

        var dto = (ResourceChunkEntityDto)serialize!.Invoke(null, [chunk])!;
        var restored = (ResourceChunkEntity)deserialize!.Invoke(null, [dto])!;

        Assert.Multiple(() =>
        {
            Assert.That(restored.MaterialId.Value, Is.EqualTo("mat_iron_ore"));
            Assert.That(restored.Purity, Is.EqualTo(0.65).Within(1e-6));
            Assert.That(restored.Yield, Is.EqualTo(0.55).Within(1e-6));
            Assert.That(restored.X, Is.EqualTo(12.5f).Within(1e-3));
            Assert.That(restored.IsActive, Is.True);
        });
    }

    [Test]
    public void FlattenXYZ_round_trips_position_list()
    {
        var flatten = GetPrivateStatic("FlattenXYZ");
        var positions = new List<(long X, long Y, long Z)>
        {
            (1, 2, 3),
            (4, 5, 6),
        };

        var flat = (long[])flatten!.Invoke(null, [positions])!;
        Assert.That(flat, Is.EqualTo(new long[] { 1, 2, 3, 4, 5, 6 }));
    }

    private static MethodInfo? GetPrivateStatic(string name) =>
        typeof(SaveGameSerializer).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static);
}