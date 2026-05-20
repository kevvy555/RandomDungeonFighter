using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Regions;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.Persistence;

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
}