using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Lightweight <see cref="ICreatureStats"/> implementation for contexts that
/// need creature stats without a full entity graph (e.g. combat calculations,
/// serialization round-trips, validation stubs).
/// </summary>
public sealed class MinimalCreatureStats : ICreatureStats
{
    public EntityId CharacterId { get; init; }

    public double CurrentCarryMass { get; set; }
    public double MaxCarryMass { get; set; }

    public double LifeforceCurrent { get; set; }
    public double LifeforceMax { get; set; }
    public double LifeforceRegenPerSecond { get; set; }

    public double StaminaCurrent { get; set; }
    public double StaminaMax { get; set; }
    public double StaminaRegenPerSecond { get; set; }
    public double ExhaustionDebt { get; set; }
    public bool SecondWindUsed { get; set; }

    public double Essence { get; set; }

    public double Strength { get; set; } = 10.0;
    public double Dexterity { get; set; } = 10.0;
    public double Intelligence { get; set; } = 10.0;
    public double CraftingSkill { get; set; } = 5.0;

    public Dictionary<string, double> Stats => new()
    {
        ["Strength"] = Strength,
        ["Dexterity"] = Dexterity,
        ["Intelligence"] = Intelligence,
        ["CraftingSkill"] = CraftingSkill
    };

    public MinimalCreatureStats(EntityId characterId)
    {
        CharacterId = characterId;
    }
}
