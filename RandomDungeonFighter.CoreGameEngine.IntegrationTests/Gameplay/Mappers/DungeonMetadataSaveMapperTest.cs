using System.Text.Json;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Dungeon;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Models;
using RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Gameplay.Mappers;

public sealed class DungeonMetadataSaveMapperTest
{
    [Test]
    public void MetadataRoundTripPreservesActualElevationAndEmptyPopulationCheckpoint()
    {
        var layout = new SphereDungeonLayout();
        layout.Levels.Add(new(2, -17, -17d/8, 10, 1));
        layout.Rooms.Add(new(7, 2, -20, 9, 3, SphereDungeonLayout.RoomShape.Circle, 1));
        layout.AllocatedSegments.Add(new(-3, 1, -3));
        var objective = new DungeonObjective(ObjectiveType.KillBoss, 7, "Kill boss");
        objective.TargetMonsterId = EntityId.New();
        objective.Activate();
        objective.Complete();
        var scenario = new DungeonScenario(1, "Lair", DungeonTheme.OrcLair, 4,
            objective, new Dictionary<int, RoomType> { [7] = RoomType.Boss }) { BossSpawned = true };
        scenario.MarkCompleted();
        var dto = new CelestialBodyStateDto
        {
            DungeonLayout = DungeonMetadataSaveMapper.CaptureLayout(layout),
            DungeonScenarios = new() { DungeonMetadataSaveMapper.CaptureScenario(scenario) },
            PopulatedLevels = new() { new(1, 2) },
            PendingKeyLevels = new() { new(1, 2) }
        };
        var restored = new CelestialBodyState();
        DungeonMetadataSaveMapper.Restore(JsonSerializer.Deserialize<CelestialBodyStateDto>(
            JsonSerializer.Serialize(dto))!, restored);
        Assert.That(restored.DungeonLayout!.Levels, Is.EqualTo(layout.Levels));
        Assert.That(restored.DungeonLayout.Rooms, Is.EqualTo(layout.Rooms));
        Assert.That(restored.DungeonLayout.AllocatedSegments, Is.EqualTo(layout.AllocatedSegments));
        Assert.That(restored.PopulatedLevels, Does.Contain((1, 2)));
        Assert.That(restored.PendingKeyLevels, Does.Contain((1, 2)));
        Assert.That(restored.DungeonScenarios[1].Objective.TargetMonsterId, Is.EqualTo(objective.TargetMonsterId));
        Assert.That(restored.DungeonScenarios[1].Objective.State, Is.EqualTo(ObjectiveState.Completed));
        Assert.That(restored.DungeonScenarios[1].IsCompleted, Is.True);
    }

    [Test]
    public void LegacyMissingMetadataDoesNotInventLayoutOrModifyGeometry()
    {
        var state = new CelestialBodyState();
        state.SetDug(1, 2, 3);
        DungeonMetadataSaveMapper.Restore(new CelestialBodyStateDto(), state);
        Assert.That(state.DungeonLayout, Is.Null);
        Assert.That(state.DungeonScenarios, Is.Empty);
        Assert.That(state.PopulatedLevels, Is.Empty);
        Assert.That(state.IsDug(1, 2, 3), Is.True);
    }
}
