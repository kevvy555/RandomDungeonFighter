using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Spatial;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Shared creature-vs-creature melee orchestration: range, dungeon index, LOS, hit chance,
/// <see cref="CombatService.ResolveCombat"/>, knockback (monster defender), injury drops, and
/// severance bridges for presentation.
/// </summary>
public sealed class CreatureMeleeCombatService
{
    private static readonly Random s_sharedRng = new();

    private readonly CombatService _combatService;
    private readonly MonsterService _monsterService;
    private readonly SpeciesDefinitionStore _speciesStore;
    private readonly Random _rng;

    public CreatureMeleeCombatService(
        CombatService combatService,
        MonsterService monsterService,
        SpeciesDefinitionStore speciesStore,
        Random? rng = null)
    {
        _combatService = combatService ?? throw new ArgumentNullException(nameof(combatService));
        _monsterService = monsterService ?? throw new ArgumentNullException(nameof(monsterService));
        _speciesStore = speciesStore ?? throw new ArgumentNullException(nameof(speciesStore));
        _rng = rng ?? s_sharedRng;
    }

    /// <summary>
    /// Scales weapon-derived raw damage and strike intensity by injury strength multiplier.
    /// </summary>
    public static CombatAttackResult? ScaleWeaponAttackForInjury(CombatAttackResult? weaponAttack, double strengthMul)
    {
        if (weaponAttack is null || strengthMul == 1.0)
            return weaponAttack;
        var a = weaponAttack.Attack;
        var scaledAttack = new AttackDefinition
        {
            RawDamage = a.RawDamage * strengthMul,
            StrikeIntensity = a.StrikeIntensity * strengthMul,
            WeaponSurfaceHardness = a.WeaponSurfaceHardness,
            WeaponType = a.WeaponType,
            WeaponMass = a.WeaponMass,
            WeaponContactVolume = a.WeaponContactVolume
        };
        return weaponAttack with { Attack = scaledAttack };
    }

    /// <summary>
    /// Player attacks the nearest valid monster (depth + optional dungeon index, LOS, then hit roll).
    /// </summary>
    public PlayerMeleeAttackResult ResolvePlayerVsNearestMonster(PlayerMeleeAttackRequest request)
    {
        var attacker = request.Attacker;

        var meleeRange = _monsterService.GetWeaponReach(attacker);

        var best = FindNearestAliveMonster(
            request.PlayerAbsX, request.PlayerAbsY, request.DepthLevel,
            request.PlayerDungeonIndex, meleeRange);
        if (best is null)
        {
            return new PlayerMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.NoTargetInRange,
                ConsumedSwingAtTarget = false
            };
        }

        if (IsMeleeLineOfSightBlocked(
                request.PlayerAbsX, request.PlayerAbsY, best.X, best.Y,
                request.Geometry, request.PlayerAbsZ, request.Doors))
        {
            return new PlayerMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.LineOfSightBlocked,
                Monster = best,
                FeedbackWorldX = best.X,
                FeedbackWorldY = best.Y,
                ConsumedSwingAtTarget = false
            };
        }

        var injuryMods = _monsterService.GetCombatInjuryModifiers(attacker);
        if (!RollMeleeHitSucceeded(attacker, best, injuryMods))
        {
            return new PlayerMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.PreRollMiss,
                Monster = best,
                FeedbackWorldX = best.X,
                FeedbackWorldY = best.Y,
                ConsumedSwingAtTarget = true
            };
        }

        var (scaledAttack, _) = BuildAndScaleAttack(attacker, injuryMods);

        var outcome = ExecuteMeleeCombatPipeline(attacker, best, scaledAttack);

        var postPipeline = ApplyPostPipelineEffects(
            attacker, best, outcome,
            best.X, best.Y, best.DepthLevel, best.DungeonIndex,
            request.PlayerAbsX, request.PlayerAbsY);

        if (postPipeline.ApplyKnockback)
        {
            best.AttackCooldownRemaining = MathF.Max(best.AttackCooldownRemaining, 0.15f);
            best.X += postPipeline.KnockbackDeltaX;
            best.Y += postPipeline.KnockbackDeltaY;
        }

        return new PlayerMeleeAttackResult
        {
            Kind = postPipeline.Kind,
            Monster = best,
            FeedbackDamage = postPipeline.FeedbackDamage,
            FeedbackWorldX = best.X,
            FeedbackWorldY = best.Y,
            HitOutcome = outcome,
            SeveredParts = postPipeline.SeveredParts,
            ConsumedSwingAtTarget = true
        };
    }

    /// <summary>
    /// One monster melee attempt vs the player (LOS, hit roll, pipeline, knockback intent).
    /// </summary>
    public MonsterMeleeAttackResult ResolveMonsterVsPlayer(MonsterMeleeAttackRequest request)
    {
        var attacker = request.Attacker;
        var player = request.Player;

        if (request.PlayerDungeonIndex >= 0 && attacker.DungeonIndex != request.PlayerDungeonIndex)
        {
            return new MonsterMeleeAttackResult { Kind = MeleeStrikeOutcomeKind.NoTargetInRange };
        }

        if (IsMeleeLineOfSightBlocked(
                attacker.X, attacker.Y, request.PlayerAbsX, request.PlayerAbsY,
                request.Geometry, request.PlayerAbsZ, request.Doors))
        {
            return new MonsterMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.LineOfSightBlocked,
                FeedbackWorldX = request.PlayerAbsX,
                FeedbackWorldY = request.PlayerAbsY
            };
        }

        var injuryMods = _monsterService.GetCombatInjuryModifiers(attacker);
        if (!RollMeleeHitSucceeded(attacker, player, injuryMods))
        {
            return new MonsterMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.PreRollMiss,
                FeedbackWorldX = request.PlayerAbsX,
                FeedbackWorldY = request.PlayerAbsY
            };
        }

        var (scaledAttack, _) = BuildAndScaleAttack(attacker, injuryMods);

        var hitOutcome = ExecuteMeleeCombatPipeline(attacker, player, scaledAttack);

        var postPipeline = ApplyPostPipelineEffects(
            attacker, player, hitOutcome,
            request.PlayerAbsX, request.PlayerAbsY, request.DepthLevel, attacker.DungeonIndex,
            attacker.X, attacker.Y);

        return new MonsterMeleeAttackResult
        {
            Kind = postPipeline.Kind,
            HitOutcome = hitOutcome,
            FeedbackDamage = postPipeline.FeedbackDamage,
            FeedbackWorldX = request.PlayerAbsX,
            FeedbackWorldY = request.PlayerAbsY,
            SeveredParts = postPipeline.SeveredParts,
            KnockbackDeltaX = postPipeline.ApplyKnockback ? postPipeline.KnockbackDeltaX : 0f,
            KnockbackDeltaY = postPipeline.ApplyKnockback ? postPipeline.KnockbackDeltaY : 0f
        };
    }

    /// <summary>
    /// Builds the attack from the wielded weapon and scales it by <paramref name="injuryMods"/> strength.
    /// Pass the same <paramref name="injuryMods"/> instance used for the pre-pipeline hit roll.
    /// </summary>
    /// <exception cref="InvalidOperationException">No weapon or attack profile (BuildCreatureAttack returned null).</exception>
    private (CombatAttackResult scaledAttack, StatModifierSet injuryMods) BuildAndScaleAttack(
        CreatureEntity attacker,
        StatModifierSet injuryMods)
    {
        var built = _monsterService.BuildCreatureAttack(attacker)
            ?? throw new InvalidOperationException(
                $"Creature '{attacker.Name}' (Id={attacker.Id}) has no weapon or attack profile. " +
                "BuildCreatureAttack returned null — ensure the creature has a valid equipped weapon.");
        var scaled = ScaleWeaponAttackForInjury(built, injuryMods.StrengthMultiplier)
            ?? throw new InvalidOperationException(
                $"Creature '{attacker.Name}' (Id={attacker.Id}) produced a null scaled attack after injury scaling.");
        return (scaled, injuryMods);
    }

    /// <summary>
    /// True when terrain or doors block a straight line from attacker to defender at the given Z slice.
    /// </summary>
    private static bool IsMeleeLineOfSightBlocked(
        float attackerX,
        float attackerY,
        float defenderX,
        float defenderY,
        VoxelGeometryState? geometry,
        long attackerAbsZ,
        DoorManager? doors)
    {
        if (geometry is null)
            return false;
        return MonsterAI.IsLosBlocked(
            attackerX, attackerY, defenderX, defenderY,
            geometry, attackerAbsZ, doors: doors);
    }

    /// <summary>
    /// Pre-pipeline hit chance roll (W09).
    /// </summary>
    private bool RollMeleeHitSucceeded(
        CreatureEntity attacker,
        CreatureEntity defender,
        StatModifierSet injuryMods)
    {
        var handlingDemand = _monsterService.GetWeaponHandlingDemand(attacker);
        var hitChance = HitChanceCalculator.Compute(
            attacker.Strength,
            attacker.Dexterity,
            defender.Dexterity,
            attacker.BloodStrengthMultiplier,
            handlingDemand,
            injuryMods.AccuracyMultiplier,
            injuryMods.StrengthMultiplier);
        return !(_rng.NextDouble() > hitChance);
    }

    /// <summary>
    /// Runs <see cref="CombatService.ResolveCombat"/> for a scaled weapon attack.
    /// </summary>
    private CombatHitOutcome ExecuteMeleeCombatPipeline(
        CreatureEntity attacker,
        CreatureEntity defender,
        CombatAttackResult scaledAttack)
    {
        var speciesDef = ResolveDefenderSpecies(defender);
        var target = new CombatTarget { Target = defender, Attack = scaledAttack.Attack };
        var source = CombatSource.FromCreature(attacker.Id, attacker.Name);
        return _combatService.ResolveCombat(
            target,
            source,
            speciesDef,
            (EntityId?)scaledAttack.WeaponId,
            (EntityId?)scaledAttack.ContactPartId);
    }

    private SpeciesDefinition? ResolveDefenderSpecies(CreatureEntity defender)
    {
        if (string.IsNullOrEmpty(defender.SpeciesId))
            return null;
        return _speciesStore.HasSpecies(defender.SpeciesId)
            ? _speciesStore.GetSpecies(defender.SpeciesId)
            : null;
    }

    private PostPipelineResult ApplyPostPipelineEffects(
        CreatureEntity attacker,
        CreatureEntity defender,
        CombatHitOutcome outcome,
        float defenderWorldX, float defenderWorldY,
        int depthLevel, int dungeonIndex,
        float attackerX, float attackerY)
    {
        _monsterService.ApplyInjuryDropEffectsFromHit(outcome, defender, defenderWorldX, defenderWorldY, depthLevel);

        if (defender is MonsterInstance mi && mi.IsDead && mi.State == MonsterState.Alive)
            mi.State = MonsterState.Dead;

        BridgeSeveranceForDefender(defender, outcome);

        var kind = ClassifyStrikeOutcome(outcome, defender);
        var feedbackDamage = outcome.DamageForFeedback;

        var applyKb = kind is MeleeStrikeOutcomeKind.Damaged or MeleeStrikeOutcomeKind.Severed
            or MeleeStrikeOutcomeKind.Killed;

        float kbDx = 0f, kbDy = 0f;
        if (applyKb)
        {
            var dirX = defenderWorldX - attackerX;
            var dirY = defenderWorldY - attackerY;
            var dist = MathF.Sqrt(dirX * dirX + dirY * dirY);
            if (dist > 0.01f)
            {
                kbDx = dirX / dist * MonsterAI.KnockbackDistance;
                kbDy = dirY / dist * MonsterAI.KnockbackDistance;
            }

            var splatterDamage = feedbackDamage > 0
                ? feedbackDamage
                : kind == MeleeStrikeOutcomeKind.Severed ? 1.0 : 0.0;
            if (splatterDamage > 0)
            {
                _monsterService.AddHitBurst(defenderWorldX, defenderWorldY, depthLevel, dungeonIndex,
                    splatterDamage, defender.MaxHealth, defender.Blood.BloodColorPacked);
            }
        }

        IReadOnlyList<SeveredLimbInfo>? severed = null;
        if (defender.RecentlySeveredParts.Count > 0)
        {
            severed = new List<SeveredLimbInfo>(defender.RecentlySeveredParts);
            defender.ClearRecentlySeveredParts();
        }

        return new PostPipelineResult
        {
            Kind = kind,
            FeedbackDamage = feedbackDamage,
            ApplyKnockback = applyKb,
            KnockbackDeltaX = kbDx,
            KnockbackDeltaY = kbDy,
            SeveredParts = severed
        };
    }

    private MonsterInstance? FindNearestAliveMonster(
        float playerX, float playerY, int playerDepthLevel, int playerDungeonIndex, float meleeRange)
    {
        MonsterInstance? best = null;
        var bestDistSq = meleeRange * meleeRange;

        foreach (var m in _monsterService.Monsters)
        {
            if (m.State != MonsterState.Alive || m.DepthLevel != playerDepthLevel)
                continue;
            if (playerDungeonIndex >= 0 && m.DungeonIndex != playerDungeonIndex)
                continue;

            var dx = m.X - playerX;
            var dy = m.Y - playerY;
            var distSq = dx * dx + dy * dy;

            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                best = m;
            }
        }

        return best;
    }

    private void BridgeSeveranceForDefender(CreatureEntity defender, CombatHitOutcome outcome)
    {
        if (outcome.Severance is not { } severanceReport)
            return;

        defender.ClearRecentlySeveredParts();
        var limbInfo = severanceReport.ToSeveredLimbInfo(
            outcome.DamageAfterArmour, defender.SpeciesId);
        defender.InjectSeveredPart(limbInfo);

        if (severanceReport.CreatedPlacedObject is not null)
            _monsterService.PlacedObjectSink?.Add(severanceReport.CreatedPlacedObject);
    }

    private static MeleeStrikeOutcomeKind ClassifyStrikeOutcome(CombatHitOutcome outcome, CreatureEntity defender)
    {
        var dead = defender.IsDead || defender.Health <= 0f;
        if (dead)
            return MeleeStrikeOutcomeKind.Killed;

        if (outcome.Severance is not null || outcome.WoundSeverityResult == WoundSeverity.Severed)
            return MeleeStrikeOutcomeKind.Severed;

        if (outcome.StrikeLanded && outcome.DamageForFeedback > 0)
            return MeleeStrikeOutcomeKind.Damaged;

        if (outcome.StrikeLanded)
            return MeleeStrikeOutcomeKind.LandedNoDamage;

        return MeleeStrikeOutcomeKind.StrikeResolvedNoContact;
    }

    private struct PostPipelineResult
    {
        public MeleeStrikeOutcomeKind Kind;
        public double FeedbackDamage;
        public bool ApplyKnockback;
        public float KnockbackDeltaX;
        public float KnockbackDeltaY;
        public IReadOnlyList<SeveredLimbInfo>? SeveredParts;
    }
}
