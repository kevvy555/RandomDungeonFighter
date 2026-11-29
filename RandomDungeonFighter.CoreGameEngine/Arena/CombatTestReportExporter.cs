using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using RandomDungeonFighter.CoreGameEngine.Combat;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

public static class CombatTestReportExporter
{
    private static readonly JsonSerializerOptions JsonOptions = CreateOptions();

    public static string Serialize(CombatTestReport report) =>
        JsonSerializer.Serialize(report, JsonOptions);

    public static CombatTestReport Deserialize(string json) =>
        JsonSerializer.Deserialize<CombatTestReport>(json, JsonOptions)
        ?? throw new InvalidOperationException("Failed to deserialize combat test report.");

    public static void ExportToFile(CombatTestReport report, string filePath)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
            Directory.CreateDirectory(directory);

        File.WriteAllText(filePath, Serialize(report));
    }

    public static CombatTestReport ImportFromFile(string filePath)
    {
        var json = File.ReadAllText(filePath);
        return Deserialize(json);
    }

    public static string BuildDefaultReportPath(CombatScenario scenario)
    {
        CombatTestToolPaths.EnsureDirectoriesExist();
        var fileName = CombatTestToolPaths.BuildReportFileName(
            scenario.Name,
            scenario.Seed,
            DateTime.UtcNow);
        return Path.Combine(CombatTestToolPaths.ReportsDirectory, fileName);
    }

    private static JsonSerializerOptions CreateOptions() => new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
}

public static class CombatTestSummaryBuilder
{
    public static CombatTestSummary Build(
        CombatScenario scenario,
        IReadOnlyList<CombatTestRoundRecord> rounds,
        IReadOnlyList<CombatantSnapshot> finalCombatants,
        string terminationReason,
        double totalSimulatedTime)
    {
        var actions = rounds.SelectMany(r => r.Actions).ToList();
        var hits = actions.Count(a =>
            a.OutcomeType is MeleeStrikeOutcomeKind.Damaged
                or MeleeStrikeOutcomeKind.Severed
                or MeleeStrikeOutcomeKind.Killed
                or MeleeStrikeOutcomeKind.LandedNoDamage);
        var misses = actions.Count(a =>
            a.OutcomeType is MeleeStrikeOutcomeKind.PreRollMiss
                or MeleeStrikeOutcomeKind.StrikeResolvedNoContact
                or MeleeStrikeOutcomeKind.NoTargetInRange
                or MeleeStrikeOutcomeKind.LineOfSightBlocked);
        var severances = actions.Count(a =>
            a.OutcomeType == MeleeStrikeOutcomeKind.Severed || a.HitOutcome?.Severed == true);
        var lethal = actions.Count(a => a.HitOutcome?.IsLethal == true || a.OutcomeType == MeleeStrikeOutcomeKind.Killed);

        var playerFinal = finalCombatants.FirstOrDefault(c => c.Side == CombatantSide.Player);
        var monsterFinal = finalCombatants.FirstOrDefault(c => c.Side == CombatantSide.Monster);

        var playerDeathAction = actions.LastOrDefault(a =>
            a.DefenderRole == CombatantSide.Player && (a.OutcomeType == MeleeStrikeOutcomeKind.Killed || a.DefenderAfter?.IsAlive == false));
        var monsterDeathAction = actions.LastOrDefault(a =>
            a.DefenderRole == CombatantSide.Monster && (a.OutcomeType == MeleeStrikeOutcomeKind.Killed || a.DefenderAfter?.IsAlive == false));

        var winner = ResolveWinner(playerFinal, monsterFinal, terminationReason);

        var weaponBreaks = actions
            .Where(a => a.WeaponWear?.BecameUnusable == true)
            .Select(a => $"{a.ActorRole} weapon broke in round {a.RoundNumber}")
            .Distinct()
            .ToList();

        var armourDestroyed = actions
            .SelectMany(a => a.ArmourImpacts.Where(i => i.Destroyed))
            .Select(i => $"Armour {i.ArmourItemId} destroyed on {i.ProtectedBodyPart}")
            .Distinct()
            .ToList();

        return new CombatTestSummary
        {
            TerminationReason = terminationReason,
            WinnerState = winner,
            PlayerDeathRound = playerDeathAction?.RoundNumber,
            PlayerDeathTime = playerDeathAction?.ActionEndTime,
            MonsterDeathRound = monsterDeathAction?.RoundNumber,
            MonsterDeathTime = monsterDeathAction?.ActionEndTime,
            TotalRounds = rounds.Count,
            TotalActions = actions.Count,
            TotalHits = hits,
            TotalMisses = misses,
            TotalSeverances = severances,
            TotalLethalEvents = lethal,
            TotalSimulatedTime = totalSimulatedTime,
            WeaponBreakSummary = weaponBreaks,
            ArmourDestructionSummary = armourDestroyed
        };
    }

    private static string ResolveWinner(
        CombatantSnapshot? player,
        CombatantSnapshot? monster,
        string terminationReason)
    {
        if (terminationReason == "Cancelled")
            return "Cancelled";
        if (player?.IsAlive == true && monster?.IsAlive != true)
            return "Player";
        if (monster?.IsAlive == true && player?.IsAlive != true)
            return "Monster";
        if (player?.IsAlive != true && monster?.IsAlive != true)
            return "Draw";
        return "Ongoing";
    }
}
