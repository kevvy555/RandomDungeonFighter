using System.Reflection;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Session;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Gameplay.Persistence;

[TestFixture]
public sealed class SaveGameSerializerSliceTest
{
    private static object? InvokeStatic(string name, params object?[] args)
    {
        var method = typeof(SaveGameSerializer).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static);
        Assert.That(method, Is.Not.Null, $"Expected static mapper {name}");
        return method!.Invoke(null, args);
    }

    [Test]
    public void SpatialCoordinateDto_round_trip_preserves_segment_and_local()
    {
        var coord = new SpatialCoordinate(new SegmentAddress(2, 3, 4), new LocalPosition(1.5f, 2.25f, 0.75f));

        var dto = (SpatialCoordinateDto)InvokeStatic("ToSpatialCoordinateDto", coord)!;
        var restored = (SpatialCoordinate)InvokeStatic("FromSpatialCoordinateDto", dto)!;

        Assert.Multiple(() =>
        {
            Assert.That(restored.Segment.SegX, Is.EqualTo(2));
            Assert.That(restored.Segment.SegY, Is.EqualTo(3));
            Assert.That(restored.Segment.SegZ, Is.EqualTo(4));
            Assert.That(restored.Local.X, Is.EqualTo(1.5f).Within(1e-5f));
            Assert.That(restored.Local.Y, Is.EqualTo(2.25f).Within(1e-5f));
            Assert.That(restored.Local.Z, Is.EqualTo(0.75f).Within(1e-5f));
        });
    }

    [Test]
    public void ControllerStateDto_round_trip_preserves_surface_and_player_fields()
    {
        var snapshot = new ControllerSnapshot
        {
            SurfaceMode = true,
            UndergroundMode = false,
            SpaceMode = false,
            ZSliceZ = 12,
            SphereTheta = 0.25f,
            SpherePhi = 1.1f,
            PlayerX = 99.5f,
            PlayerY = 44.25f,
        };

        var dto = (ControllerStateDto)InvokeStatic("ToControllerStateDto", snapshot)!;
        var restored = (ControllerSnapshot)InvokeStatic("FromControllerStateDto", dto)!;

        Assert.Multiple(() =>
        {
            Assert.That(restored.SurfaceMode, Is.True);
            Assert.That(restored.UndergroundMode, Is.False);
            Assert.That(restored.ZSliceZ, Is.EqualTo(12));
            Assert.That(restored.SphereTheta, Is.EqualTo(0.25f).Within(1e-6f));
            Assert.That(restored.SpherePhi, Is.EqualTo(1.1f).Within(1e-6f));
            Assert.That(restored.PlayerX, Is.EqualTo(99.5f).Within(1e-6f));
            Assert.That(restored.PlayerY, Is.EqualTo(44.25f).Within(1e-6f));
        });
    }

    [Test]
    public void MaterialProfileDto_round_trip_preserves_default_and_vein_entries()
    {
        var profile = new BodyMaterialProfile(
            new DefinitionId("mat_stone"),
            [
                new DepthBand(
                    0f, 0.5f,
                    new DefinitionId("mat_stone"),
                    [
                        new VeinEntry(new DefinitionId("mat_iron"), CellSize: 4, SpawnChance: 0.2f,
                            MinRadius: 1f, MaxRadius: 2f, SizeExponent: 1.5f, Rarity: 3f)
                    ])
            ]);

        var dto = (BodyMaterialProfileDto)InvokeStatic("SerializeMaterialProfile", profile)!;
        var restored = (BodyMaterialProfile)InvokeStatic("DeserializeMaterialProfile", dto)!;

        Assert.Multiple(() =>
        {
            Assert.That(restored.DefaultMaterialId.Value, Is.EqualTo("mat_stone"));
            Assert.That(restored.DepthBands, Has.Count.EqualTo(1));
            Assert.That(restored.DepthBands[0].VeinEntries[0].MaterialId.Value, Is.EqualTo("mat_iron"));
            Assert.That(restored.DepthBands[0].VeinEntries[0].SpawnChance, Is.EqualTo(0.2f).Within(1e-5f));
        });
    }

    [Test]
    public void DoorDto_round_trip_preserves_lock_and_geometry_fields()
    {
        var doorId = EntityId.New();
        var door = new DoorInstance(doorId)
        {
            StructureId = 7,
            Position = new SpatialCoordinate(new SegmentAddress(10, 20, 30), new LocalPosition(0, 0, 0)),
            Width = 2,
            FaceDirection = CardinalDirection.East,
            IsLocked = true,
            LinkedKeyId = EntityId.New(),
            MaterialId = new DefinitionId("mat_iron"),
            Durability = 40,
            MaxDurability = 100,
            MaterialSurfaceHardness = 55,
        };

        var dto = (DoorInstanceDto)InvokeStatic("SerializeDoor", door)!;
        var restored = (DoorInstance)InvokeStatic("DeserializeDoor", dto)!;

        Assert.Multiple(() =>
        {
            Assert.That(restored.DoorId, Is.EqualTo(door.DoorId));
            Assert.That(restored.AbsX, Is.EqualTo(10));
            Assert.That(restored.AbsY, Is.EqualTo(20));
            Assert.That(restored.AbsZ, Is.EqualTo(30));
            Assert.That(restored.IsLocked, Is.True);
            Assert.That(restored.LinkedKeyId, Is.EqualTo(door.LinkedKeyId));
            Assert.That(restored.MaterialId.Value, Is.EqualTo("mat_iron"));
            Assert.That(restored.MaterialSurfaceHardness, Is.EqualTo(55).Within(1e-9));
        });
    }

    [Test]
    public void ResourceChunkDto_round_trip_preserves_dimensions_and_purity()
    {
        var chunk = new ResourceChunkEntity(
            new DefinitionId("mat_iron"),
            width: 0.2,
            height: 0.3,
            depth: 0.1,
            purity: 0.85,
            yield: 0.9,
            densityResolver: _ => 7800.0)
        {
            X = 5f,
            Y = 6f,
            Z = 7f,
            IsActive = true,
        };

        var dto = (ResourceChunkEntityDto)InvokeStatic("SerializeResourceChunk", chunk)!;
        var restored = (ResourceChunkEntity)InvokeStatic("DeserializeResourceChunk", dto)!;

        Assert.Multiple(() =>
        {
            Assert.That(restored.Id, Is.EqualTo(chunk.Id));
            Assert.That(restored.MaterialId.Value, Is.EqualTo("mat_iron"));
            Assert.That(restored.Width, Is.EqualTo(0.2).Within(1e-6));
            Assert.That(restored.Height, Is.EqualTo(0.3).Within(1e-6));
            Assert.That(restored.Depth, Is.EqualTo(0.1).Within(1e-6));
            Assert.That(restored.Purity, Is.EqualTo(0.85).Within(1e-6));
            Assert.That(restored.X, Is.EqualTo(5f).Within(1e-5f));
            Assert.That(restored.IsActive, Is.True);
        });
    }
}
