using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

public sealed class CombatTestWeaponWearBlock
{
    public double ConditionBefore { get; set; }
    public double ConditionAfter { get; set; }
    public bool WearApplied { get; set; }
    public bool RootSpent { get; set; }
    public bool BecameUnusable { get; set; }
}

public sealed class CombatTestArmourImpactBlock
{
    public string ArmourItemId { get; set; } = string.Empty;
    public string ArmourPartId { get; set; } = string.Empty;
    public string ProtectedBodyPart { get; set; } = string.Empty;
    public string MaterialId { get; set; } = string.Empty;
    public double DurabilityBefore { get; set; }
    public double DurabilityLoss { get; set; }
    public double DurabilityAfter { get; set; }
    public bool Destroyed { get; set; }
    public List<string> ExposedBodyParts { get; set; } = new();
}

public sealed class CombatTestWoundEventBlock
{
    public string BodyPart { get; set; } = string.Empty;
    public string AppliedWoundType { get; set; } = string.Empty;
    public string PreviousSeverity { get; set; } = string.Empty;
    public string NewSeverity { get; set; } = string.Empty;
    public bool Severed { get; set; }
    public double BleedRateAfter { get; set; }
}

public sealed class CombatTestHitOutcomeBlock
{
    public double RawDamage { get; set; }
    public double DamageAfterArmour { get; set; }
    public string WoundSeverity { get; set; } = string.Empty;
    public string PenetrationDepth { get; set; } = string.Empty;
    public double BleedRateChange { get; set; }
    public bool IsLethal { get; set; }
    public string HitBodyPart { get; set; } = string.Empty;
    public List<string> OrgansHit { get; set; } = new();
    public List<CombatLogInjuryEffect> InjuryEffects { get; set; } = new();
    public List<CombatLogDeathTimer> DeathTimersStarted { get; set; } = new();
    public bool Severed { get; set; }
}

public sealed class CombatTestActionRecord
{
    public int RoundNumber { get; set; }
    public int ActionOrder { get; set; }
    public CombatantSide ActorRole { get; set; }
    public CombatantSide DefenderRole { get; set; }
    public double ActionStartTime { get; set; }
    public double ActionEndTime { get; set; }
    public MeleeStrikeOutcomeKind OutcomeType { get; set; }
    public string? SkipReason { get; set; }
    public CombatTestHitOutcomeBlock? HitOutcome { get; set; }
    public CombatTestWeaponWearBlock? WeaponWear { get; set; }
    public List<CombatTestArmourImpactBlock> ArmourImpacts { get; set; } = new();
    public CombatTestWoundEventBlock? WoundEvent { get; set; }
    public CombatantSnapshot? ActorBefore { get; set; }
    public CombatantSnapshot? ActorAfter { get; set; }
    public CombatantSnapshot? DefenderBefore { get; set; }
    public CombatantSnapshot? DefenderAfter { get; set; }
}

public sealed class CombatTestRoundRecord
{
    public int RoundNumber { get; set; }
    public double SimulationTimeAtStart { get; set; }
    public double SimulationTimeAtEnd { get; set; }
    public string ContinuationState { get; set; } = "Continued";
    public List<CombatTestActionRecord> Actions { get; set; } = new();
}

public sealed class CombatTestSummary
{
    public string TerminationReason { get; set; } = string.Empty;
    public string WinnerState { get; set; } = string.Empty;
    public int? PlayerDeathRound { get; set; }
    public double? PlayerDeathTime { get; set; }
    public int? MonsterDeathRound { get; set; }
    public double? MonsterDeathTime { get; set; }
    public int TotalRounds { get; set; }
    public int TotalActions { get; set; }
    public int TotalHits { get; set; }
    public int TotalMisses { get; set; }
    public int TotalSeverances { get; set; }
    public int TotalLethalEvents { get; set; }
    public double TotalSimulatedTime { get; set; }
    public List<string> WeaponBreakSummary { get; set; } = new();
    public List<string> ArmourDestructionSummary { get; set; } = new();
}

public sealed class CombatTestReport
{
    public const string CurrentSchemaVersion = "1.0";

    public string SchemaVersion { get; set; } = CurrentSchemaVersion;
    public string ToolVersion { get; set; } = "1.0.0";
    public DateTime GeneratedAtUtc { get; set; } = DateTime.UtcNow;
    public CombatScenario Scenario { get; set; } = CombatScenario.CreateDefault();
    public List<CombatantSnapshot> InitialCombatants { get; set; } = new();
    public List<CombatantSnapshot> FinalCombatants { get; set; } = new();
    public List<CombatTestRoundRecord> Rounds { get; set; } = new();
    public CombatTestSummary Summary { get; set; } = new();
}
