using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Monsters;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Dungeon;

/// <summary>Shared boss-completion and ingot reward rules. Reward chunks are
/// actual loot on the defeated creature and cannot be granted a second time.</summary>
public static class DungeonRewardService
{
    public static bool TryComplete(DungeonScenario scenario, MonsterInstance boss,
        IDefinitionStore definitions, Random rng)
    {
        if (scenario.IsCompleted || scenario.Objective.State != ObjectiveState.InProgress ||
            scenario.Objective.TargetMonsterId != boss.Id || boss.MonsterTier != MonsterTier.Boss ||
            !(boss.IsDead || boss.State == MonsterState.Dead)) return false;
        var rewards = IngotRewardGenerator.Generate(scenario.Difficulty, definitions, rng);
        var chunks = new List<ResourceChunkEntity>();
        double Density(DefinitionId id) => definitions.TryGetMaterial(id, out var material)
            ? material.BaseProps.Density : 7800.0;
        foreach (var (materialId, weightKg) in rewards)
        {
            var density = Density(materialId);
            var volume = density > 0 ? weightKg / density : .001;
            var dimension = Math.Pow(volume, 1.0/3.0);
            chunks.Add(new ResourceChunkEntity(materialId,dimension,dimension,dimension,
                .9 + rng.NextDouble()*.1,1,Density) { Position = boss.Position, IsActive = true });
        }
        if (!scenario.Objective.Complete()) return false;
        scenario.MarkCompleted();
        foreach (var chunk in chunks) boss.AddResourceChunk(chunk);
        return true;
    }

    public static DungeonCompletionRecord CreateRecord(DungeonScenario scenario, DateTime completedAtUtc) => new()
    {
        DungeonName = scenario.DungeonName, CompletedAtUtc = completedAtUtc,
        Difficulty = scenario.Difficulty, BossName = scenario.BossName ?? "",
        BossStrength = scenario.BossStrength
    };
}
