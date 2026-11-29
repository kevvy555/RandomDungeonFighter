using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>Side label for combat test reporting.</summary>
public enum CombatantSide
{
    Player,
    Monster
}

/// <summary>Engine-agnostic combatant state snapshot for reports and UI.</summary>
public sealed class CombatantSnapshot
{
    public CombatantSide Side { get; init; }
    public string DisplayName { get; init; } = string.Empty;
    public string SpeciesId { get; init; } = string.Empty;
    public double Strength { get; init; }
    public double Dexterity { get; init; }
    public double Intelligence { get; init; }
    public double StaminaCurrent { get; init; }
    public double StaminaMax { get; init; }
    public double BloodRatio { get; init; }
    public double TotalBleedRate { get; init; }
    public bool IsAlive { get; init; }
    public string? DeathCause { get; init; }
    public string WeaponSummary { get; init; } = string.Empty;
    public double WeaponCondition { get; init; }
    public string ArmourSummary { get; init; } = string.Empty;
    public Dictionary<string, string> WoundSummaryByPart { get; init; } = new(StringComparer.Ordinal);
    public List<string> ActiveDeathTimers { get; init; } = new();
}

/// <summary>Captures combatant state from live entities.</summary>
public static class CombatantSnapshotBuilder
{
    public static CombatantSnapshot FromPlayer(Character player, ItemStorageService storage)
    {
        return Build(player, CombatantSide.Player, player.Name ?? "Player", storage);
    }

    public static CombatantSnapshot FromMonster(MonsterInstance monster, ItemStorageService storage)
    {
        return Build(monster, CombatantSide.Monster, monster.Name ?? "Monster", storage);
    }

    private static CombatantSnapshot Build(CreatureEntity creature, CombatantSide side, string name, ItemStorageService storage)
    {
        var bleedRate = creature.BodyParts.Sum(p => p.ActiveBleedRate);
        var weaponSummary = "Unarmed";
        var weaponCondition = 0.0;
        if (creature.MainHandItemId is { } weaponId)
        {
            var weapon = storage.GetItem(weaponId);
            if (weapon is not null)
            {
                weaponSummary = weapon.Name ?? weaponId.ToString();
                weaponCondition = GetWeaponCondition(weapon);
            }
        }

        var armourItems = storage.GetItemsForCharacter(creature.Id)
            .Where(i => i.IsWearable && i.ArmourCoverage is { Count: > 0 })
            .ToList();
        var armourSummary = armourItems.Count == 0
            ? "None"
            : string.Join(", ", armourItems.Select(i => $"{i.Name} ({GetAverageArmourCondition(i):P0})"));

        var wounds = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var part in creature.BodyParts)
        {
            var severity = part.CurrentWound;
            if (severity == WoundSeverity.None && !part.IsSevered)
                continue;
            var key = part.SideIndex >= 0 ? $"{part.PartType}:{part.SideIndex}" : part.PartType.ToString();
            wounds[key] = part.IsSevered ? "Severed" : severity.ToString();
        }

        return new CombatantSnapshot
        {
            Side = side,
            DisplayName = name,
            SpeciesId = creature.SpeciesId,
            Strength = creature.Strength,
            Dexterity = creature.Dexterity,
            Intelligence = creature.Intelligence,
            StaminaCurrent = creature.StaminaCurrent,
            StaminaMax = creature.StaminaMax,
            BloodRatio = creature.Blood.BloodRatio,
            TotalBleedRate = bleedRate,
            IsAlive = !creature.IsDead && creature.Blood.BloodRatio > 0,
            DeathCause = creature.DeathState?.CauseOfDeath,
            WeaponSummary = weaponSummary,
            WeaponCondition = weaponCondition,
            ArmourSummary = armourSummary,
            WoundSummaryByPart = wounds,
            ActiveDeathTimers = creature.DeathState?.ActiveTimers
                .Select(t => $"{t.OrganType}:{t.RemainingGameSeconds:F1}s")
                .ToList() ?? new List<string>()
        };
    }

    public static double GetWeaponCondition(ItemInstance weapon)
    {
        if (!weapon.Parts.TryGetValue(weapon.RootPartId, out var root))
            return 0.0;
        return root.Durability.Current01;
    }

    public static double GetAverageArmourCondition(ItemInstance armour)
    {
        if (armour.Parts.Count == 0)
            return 0.0;
        return armour.Parts.Values.Average(p => p.Durability.Current01);
    }
}
