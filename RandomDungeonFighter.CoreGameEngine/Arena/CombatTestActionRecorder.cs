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

/// <summary>Builds rich per-action records for combat test reports.</summary>
public sealed class CombatTestActionRecorder
{
    private readonly ItemStorageService _itemStorage;
    private readonly List<CombatTestRoundRecord> _rounds = new();
    private CombatTestRoundRecord? _currentRound;

    public CombatTestActionRecorder(ItemStorageService itemStorage)
    {
        _itemStorage = itemStorage ?? throw new ArgumentNullException(nameof(itemStorage));
    }

    public IReadOnlyList<CombatTestRoundRecord> Rounds => _rounds;

    public void Reset()
    {
        _rounds.Clear();
        _currentRound = null;
    }

    public void BeginRound(int roundNumber, double simulationTime)
    {
        _currentRound = new CombatTestRoundRecord
        {
            RoundNumber = roundNumber,
            SimulationTimeAtStart = simulationTime
        };
        _rounds.Add(_currentRound);
    }

    public void EndRound(double simulationTime, bool continued)
    {
        if (_currentRound is null)
            return;
        _currentRound.SimulationTimeAtEnd = simulationTime;
        _currentRound.ContinuationState = continued ? "Continued" : "Terminated";
        _currentRound = null;
    }

    public CombatTestActionRecord RecordAction(
        int roundNumber,
        int actionOrder,
        CombatantSide actorRole,
        CombatantSide defenderRole,
        double actionStartTime,
        double actionEndTime,
        MeleeStrikeOutcomeKind outcomeType,
        Character player,
        MonsterInstance monster,
        CombatHitOutcome? hitOutcome = null,
        string? skipReason = null)
    {
        var actor = actorRole == CombatantSide.Player ? (CreatureEntity)player : monster;
        var defender = defenderRole == CombatantSide.Player ? (CreatureEntity)player : monster;

        var actorBefore = Snapshot(actorRole, player, monster);
        var defenderBefore = Snapshot(defenderRole, player, monster);

        var weaponBefore = actor.MainHandItemId is { } weaponId ? _itemStorage.GetItem(weaponId) : null;
        var weaponConditionBefore = weaponBefore is null ? 0.0 : CombatantSnapshotBuilder.GetWeaponCondition(weaponBefore);

        var record = new CombatTestActionRecord
        {
            RoundNumber = roundNumber,
            ActionOrder = actionOrder,
            ActorRole = actorRole,
            DefenderRole = defenderRole,
            ActionStartTime = actionStartTime,
            ActionEndTime = actionEndTime,
            OutcomeType = outcomeType,
            SkipReason = skipReason,
            ActorBefore = actorBefore,
            DefenderBefore = defenderBefore
        };

        if (hitOutcome is not null)
        {
            record.HitOutcome = BuildHitOutcomeBlock(hitOutcome);
            record.ArmourImpacts.AddRange(BuildArmourImpacts(hitOutcome));
            record.WoundEvent = BuildWoundEvent(hitOutcome, defender);
        }

        var weaponAfter = actor.MainHandItemId is { } afterWeaponId ? _itemStorage.GetItem(afterWeaponId) : null;
        var weaponConditionAfter = weaponAfter is null ? 0.0 : CombatantSnapshotBuilder.GetWeaponCondition(weaponAfter);

        if (weaponBefore is not null)
        {
            record.WeaponWear = new CombatTestWeaponWearBlock
            {
                ConditionBefore = weaponConditionBefore,
                ConditionAfter = weaponConditionAfter,
                WearApplied = hitOutcome?.AttackerWeaponWearApplied == true,
                RootSpent = hitOutcome?.AttackerWeaponRootSpentAfterWear == true,
                BecameUnusable = !WeaponMeleeUsability.IsWeaponUsableForMelee(weaponAfter)
            };
        }

        record.ActorAfter = Snapshot(actorRole, player, monster);
        record.DefenderAfter = Snapshot(defenderRole, player, monster);

        _currentRound?.Actions.Add(record);
        return record;
    }

    private CombatantSnapshot Snapshot(CombatantSide side, Character player, MonsterInstance monster) =>
        side == CombatantSide.Player
            ? CombatantSnapshotBuilder.FromPlayer(player, _itemStorage)
            : CombatantSnapshotBuilder.FromMonster(monster, _itemStorage);

    private static CombatTestHitOutcomeBlock BuildHitOutcomeBlock(CombatHitOutcome outcome)
    {
        var block = new CombatTestHitOutcomeBlock
        {
            RawDamage = outcome.RawDamage,
            DamageAfterArmour = outcome.DamageAfterArmour,
            WoundSeverity = outcome.WoundSeverityResult.ToString(),
            PenetrationDepth = outcome.PenetrationDepthResult.ToString(),
            BleedRateChange = outcome.BleedRateChange,
            IsLethal = outcome.IsLethal,
            Severed = outcome.Severance is not null
        };

        if (outcome.HitBodyPart is not null)
            block.HitBodyPart = outcome.HitBodyPart.PartType.ToString();

        foreach (var organ in outcome.OrgansHit)
            block.OrgansHit.Add(organ.PartType.ToString());

        foreach (var effect in outcome.InjuryEffectsTriggered)
        {
            block.InjuryEffects.Add(new CombatLogInjuryEffect
            {
                AffectedStat = effect.AffectedStat,
                Multiplier = effect.Multiplier,
                SpecialEffect = effect.SpecialEffect,
                SourcePartType = effect.SourcePartType.ToString(),
                TriggeringSeverity = effect.TriggeringSeverity.ToString()
            });
        }

        foreach (var timer in outcome.DeathTimersStarted)
        {
            block.DeathTimersStarted.Add(new CombatLogDeathTimer
            {
                OrganName = timer.OrganType,
                RemainingSeconds = timer.RemainingGameSeconds
            });
        }

        return block;
    }

    private static List<CombatTestArmourImpactBlock> BuildArmourImpacts(CombatHitOutcome outcome)
    {
        var impacts = new List<CombatTestArmourImpactBlock>();
        foreach (var entry in outcome.ArmourBreakEntries)
        {
            impacts.Add(new CombatTestArmourImpactBlock
            {
                ArmourItemId = entry.ArmourItemId.ToString(),
                ArmourPartId = entry.BrokenPartId.ToString(),
                MaterialId = entry.MaterialId.ToString(),
                Destroyed = true,
                ExposedBodyParts = entry.ExposedBodyParts.Select(id => id.ToString()).ToList()
            });
        }

        return impacts;
    }

    private static CombatTestWoundEventBlock? BuildWoundEvent(CombatHitOutcome outcome, CreatureEntity defender)
    {
        if (outcome.HitBodyPart is null)
            return null;

        var part = defender.BodyParts.FirstOrDefault(p => p.ComponentId == outcome.HitBodyPart.ComponentId);
        if (part is null)
            return null;

        return new CombatTestWoundEventBlock
        {
            BodyPart = part.PartType.ToString(),
            AppliedWoundType = outcome.WoundSeverityResult.ToString(),
            NewSeverity = part.CurrentWound.ToString(),
            Severed = part.IsSevered || outcome.Severance is not null,
            BleedRateAfter = part.ActiveBleedRate
        };
    }
}
