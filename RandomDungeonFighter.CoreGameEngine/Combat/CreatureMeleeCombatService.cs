using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Height;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;
using RandomDungeonFighter.CoreGameEngine.Doors;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

public sealed class CreatureMeleeCombatService
{
    private static readonly Random s_sharedRng = new();

    private readonly CombatService _combatService;
    private readonly MonsterService _monsterService;
    private readonly SpeciesDefinitionStore _speciesStore;
    private readonly Random _rng;

    public MeleeHitboxDebugSnapshot? LastMeleeHitboxDebugSnapshot { get; private set; }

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

    /// <summary>Clears the last melee hitbox debug snapshot (e.g. when collision overlay is off).</summary>
    public void ClearMeleeHitboxDebugSnapshot() => LastMeleeHitboxDebugSnapshot = null;

    /// <summary>
    /// Recomputes <see cref="LastMeleeHitboxDebugSnapshot"/> from the current request pose without
    /// resolving combat. Intended for debug overlay while the player swing animation is active.
    /// </summary>
    public void RefreshPlayerMeleeHitboxDebugPreview(PlayerMeleeAttackRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        UpdatePlayerMeleeHitboxDebugSnapshot(request, CollectPlayerCandidates(request), null);
    }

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

    public PlayerMeleeAttackResult ResolvePlayerVsNearestMonster(PlayerMeleeAttackRequest request)
    {
        var attacker = request.Attacker;
        var candidates = CollectPlayerCandidates(request);

        if (candidates.Count == 0)
        {
            UpdatePlayerMeleeHitboxDebugSnapshot(request, candidates, null);
            return new PlayerMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.NoTargetInRange,
                ConsumedSwingAtTarget = false
            };
        }

        var weapon = _monsterService.GetEquippedWeapon(attacker);
        if (weapon is null)
        {
            UpdatePlayerMeleeHitboxDebugSnapshot(request, candidates, null);
            return new PlayerMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.NoTargetInRange,
                ConsumedSwingAtTarget = false
            };
        }

        if (!WeaponMeleeUsability.IsWeaponUsableForMelee(weapon))
        {
            UpdatePlayerMeleeHitboxDebugSnapshot(request, candidates, Array.Empty<MeleeWeaponPartHitbox>());
            return new PlayerMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.WeaponBroken,
                ConsumedSwingAtTarget = false
            };
        }

        var originX = request.WeaponOriginWorldX ?? request.PlayerAbsX;
        var originY = request.WeaponOriginWorldY ?? request.PlayerAbsY;
        var reachTiles = request.WeaponReachTiles > 0f
            ? request.WeaponReachTiles
            : _monsterService.GetWeaponReach(attacker);
        var hitboxes = BuildWeaponHitboxes(
            attacker,
            weapon,
            originX,
            originY,
            request.AttackerFacingRadians,
            reachTiles,
            request.SwingShape,
            request.ShapeGeometry);

        UpdatePlayerMeleeHitboxDebugSnapshot(request, candidates, hitboxes);

        var contacts = new List<ContactedMonster>(candidates.Count);
        foreach (var monster in candidates)
        {
            var body = BuildCreatureBodyHitbox(monster, monster.X, monster.Y, monster.FacingAngle);
            var contactedPart = TrySelectContactedWeaponPart(hitboxes, body);
            if (!contactedPart.HasValue)
                continue;
            if (!VerticalContactPlayerAttack(attacker, monster, request))
                continue;
            contacts.Add(new ContactedMonster(monster, contactedPart.Value));
        }

        if (contacts.Count == 0)
        {
            return new PlayerMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.NoTargetInRange,
                ConsumedSwingAtTarget = false
            };
        }

        contacts.Sort((a, b) => CompareDefenderOrder(
            request.PlayerAbsX,
            request.PlayerAbsY,
            a.Monster.Id,
            a.Monster.X,
            a.Monster.Y,
            b.Monster.Id,
            b.Monster.X,
            b.Monster.Y));

        var injuryMods = _monsterService.GetCombatInjuryModifiers(attacker);
        var outcomes = new List<PlayerMeleeTargetOutcome>(contacts.Count);
        var consumedSwing = false;
        var newlyHit = new List<EntityId>();
        var attackerWeaponDroppedAsScrap = false;

        foreach (var contact in contacts)
        {
            if (!WeaponMeleeUsability.IsWeaponUsableForMelee(_monsterService.GetEquippedWeapon(attacker)))
                break;

            var monster = contact.Monster;
            if (IsMeleeLineOfSightBlocked(
                    request.PlayerAbsX,
                    request.PlayerAbsY,
                    monster.X,
                    monster.Y,
                    request.Geometry,
                    request.PlayerAbsZ,
                    request.Doors))
            {
                outcomes.Add(new PlayerMeleeTargetOutcome
                {
                    Monster = monster,
                    ContactedWeaponPartId = contact.ContactedWeaponPartId,
                    Kind = MeleeStrikeOutcomeKind.LineOfSightBlocked,
                    FeedbackWorldX = monster.X,
                    FeedbackWorldY = monster.Y
                });
                continue;
            }

            consumedSwing = true;

            if (!RollMeleeHitSucceeded(attacker, monster, injuryMods))
            {
                outcomes.Add(new PlayerMeleeTargetOutcome
                {
                    Monster = monster,
                    ContactedWeaponPartId = contact.ContactedWeaponPartId,
                    Kind = MeleeStrikeOutcomeKind.PreRollMiss,
                    FeedbackWorldX = monster.X,
                    FeedbackWorldY = monster.Y
                });
                continue;
            }

            var scaledAttack = BuildAndScaleAttack(attacker, injuryMods, contact.ContactedWeaponPartId);
            var hitOutcome = ExecuteMeleeCombatPipeline(attacker, monster, scaledAttack);
            var weaponDropped = false;
            if (hitOutcome.AttackerWeaponRootSpentAfterWear)
            {
                var dropCtx = new DropActorContext(
                    request.PlayerAbsX,
                    request.PlayerAbsY,
                    request.DepthLevel,
                    request.PlayerDungeonIndex >= 0 ? request.PlayerDungeonIndex : 0,
                    string.IsNullOrWhiteSpace(attacker.SpeciesId) ? "generic" : attacker.SpeciesId,
                    request.DropLocation,
                    request.PlayerAbsZ);
                weaponDropped = _monsterService.TryFinalizeHeldWeaponAsScrapDrop(attacker, dropCtx);
                attackerWeaponDroppedAsScrap |= weaponDropped;
            }

            var postPipeline = ApplyPostPipelineEffects(
                attacker,
                monster,
                hitOutcome,
                monster.X,
                monster.Y,
                monster.DepthLevel,
                monster.DungeonIndex,
                request.PlayerAbsX,
                request.PlayerAbsY);

            if (postPipeline.ApplyKnockback)
            {
                monster.AttackCooldownRemaining = MathF.Max(monster.AttackCooldownRemaining, 0.15f);
                monster.X += postPipeline.KnockbackDeltaX;
                monster.Y += postPipeline.KnockbackDeltaY;
            }

            outcomes.Add(new PlayerMeleeTargetOutcome
            {
                Monster = monster,
                ContactedWeaponPartId = contact.ContactedWeaponPartId,
                Kind = postPipeline.Kind,
                FeedbackDamage = postPipeline.FeedbackDamage,
                FeedbackWorldX = monster.X,
                FeedbackWorldY = monster.Y,
                HitOutcome = hitOutcome,
                SeveredParts = postPipeline.SeveredParts
            });
            if (postPipeline.Kind is MeleeStrikeOutcomeKind.Damaged or MeleeStrikeOutcomeKind.Severed
                or MeleeStrikeOutcomeKind.Killed)
                newlyHit.Add(monster.Id);
        }

        var primary = outcomes.Count > 0 ? outcomes[0] : null;
        return new PlayerMeleeAttackResult
        {
            Kind = primary?.Kind ?? MeleeStrikeOutcomeKind.NoTargetInRange,
            Monster = primary?.Monster,
            ContactedWeaponPartId = primary?.ContactedWeaponPartId ?? default,
            FeedbackDamage = primary?.FeedbackDamage ?? 0.0,
            FeedbackWorldX = primary?.FeedbackWorldX ?? 0f,
            FeedbackWorldY = primary?.FeedbackWorldY ?? 0f,
            HitOutcome = primary?.HitOutcome,
            SeveredParts = primary?.SeveredParts,
            TargetOutcomes = outcomes,
            ConsumedSwingAtTarget = consumedSwing,
            NewlyHitDefenderIds = newlyHit,
            AttackerWeaponDroppedAsScrap = attackerWeaponDroppedAsScrap
        };
    }

    public MonsterMeleeAttackResult ResolveMonsterVsPlayer(MonsterMeleeAttackRequest request)
    {
        var attacker = request.Attacker;
        var player = request.Player;

        if (request.PlayerDungeonIndex >= 0 && attacker.DungeonIndex != request.PlayerDungeonIndex)
        {
            LastMeleeHitboxDebugSnapshot = BuildSnapshot(
                request.DepthLevel,
                request.PlayerDungeonIndex,
                Array.Empty<MeleeWeaponPartHitbox>(),
                Array.Empty<MeleeBodyHitbox>(),
                Array.Empty<EntityId>());
            return new MonsterMeleeAttackResult { Kind = MeleeStrikeOutcomeKind.NoTargetInRange };
        }

        var attackerFacing = float.IsNaN(request.AttackerFacingRadians) ? attacker.FacingAngle : request.AttackerFacingRadians;
        var defenderFacing = float.IsNaN(request.DefenderFacingRadians) ? player.FacingAngle : request.DefenderFacingRadians;

        var weapon = _monsterService.GetEquippedWeapon(attacker);
        if (weapon is null)
        {
            return new MonsterMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.NoTargetInRange,
                FeedbackWorldX = request.PlayerAbsX,
                FeedbackWorldY = request.PlayerAbsY
            };
        }

        if (!WeaponMeleeUsability.IsWeaponUsableForMelee(weapon))
        {
            return new MonsterMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.WeaponBroken,
                FeedbackWorldX = request.PlayerAbsX,
                FeedbackWorldY = request.PlayerAbsY
            };
        }

        var reachTiles = request.WeaponReachTiles > 0f
            ? request.WeaponReachTiles
            : _monsterService.GetWeaponReach(attacker);
        var hitboxes = BuildWeaponHitboxes(
            attacker,
            weapon,
            attacker.X,
            attacker.Y,
            attackerFacing,
            reachTiles,
            request.SwingShape,
            request.ShapeGeometry);
        var body = BuildCreatureBodyHitbox(player, request.PlayerAbsX, request.PlayerAbsY, defenderFacing);
        var contactedPart = TrySelectContactedWeaponPart(hitboxes, body);
        LastMeleeHitboxDebugSnapshot = BuildSnapshot(
            request.DepthLevel,
            request.PlayerDungeonIndex,
            hitboxes,
            new[] { body },
            contactedPart.HasValue ? new[] { player.Id } : Array.Empty<EntityId>());

        if (!contactedPart.HasValue)
        {
            return new MonsterMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.NoTargetInRange,
                FeedbackWorldX = request.PlayerAbsX,
                FeedbackWorldY = request.PlayerAbsY
            };
        }

        if (!VerticalContactMonsterAttack(attacker, player, reachTiles, request.HeightAim, request.Posture))
        {
            return new MonsterMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.NoTargetInRange,
                FeedbackWorldX = request.PlayerAbsX,
                FeedbackWorldY = request.PlayerAbsY
            };
        }

        if (IsMeleeLineOfSightBlocked(
                attacker.X, attacker.Y, request.PlayerAbsX, request.PlayerAbsY,
                request.Geometry, request.PlayerAbsZ, request.Doors))
        {
            return new MonsterMeleeAttackResult
            {
                Kind = MeleeStrikeOutcomeKind.LineOfSightBlocked,
                ContactedWeaponPartId = contactedPart.Value,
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
                ContactedWeaponPartId = contactedPart.Value,
                FeedbackWorldX = request.PlayerAbsX,
                FeedbackWorldY = request.PlayerAbsY
            };
        }

        var scaledAttack = BuildAndScaleAttack(attacker, injuryMods, contactedPart.Value);

        var hitOutcome = ExecuteMeleeCombatPipeline(attacker, player, scaledAttack);
        if (hitOutcome.AttackerWeaponRootSpentAfterWear)
        {
            var dropCtx = new DropActorContext(
                attacker.X,
                attacker.Y,
                request.DepthLevel,
                attacker.DungeonIndex,
                string.IsNullOrWhiteSpace(attacker.SpeciesId) ? "generic" : attacker.SpeciesId,
                request.DropLocation,
                request.PlayerAbsZ);
            _monsterService.TryFinalizeHeldWeaponAsScrapDrop(attacker, dropCtx);
        }

        var postPipeline = ApplyPostPipelineEffects(
            attacker, player, hitOutcome,
            request.PlayerAbsX, request.PlayerAbsY, request.DepthLevel, attacker.DungeonIndex,
            attacker.X, attacker.Y);

        return new MonsterMeleeAttackResult
        {
            Kind = postPipeline.Kind,
            ContactedWeaponPartId = contactedPart.Value,
            HitOutcome = hitOutcome,
            FeedbackDamage = postPipeline.FeedbackDamage,
            FeedbackWorldX = request.PlayerAbsX,
            FeedbackWorldY = request.PlayerAbsY,
            SeveredParts = postPipeline.SeveredParts,
            KnockbackDeltaX = postPipeline.ApplyKnockback ? postPipeline.KnockbackDeltaX : 0f,
            KnockbackDeltaY = postPipeline.ApplyKnockback ? postPipeline.KnockbackDeltaY : 0f
        };
    }

    private List<MonsterInstance> CollectPlayerCandidates(PlayerMeleeAttackRequest request)
    {
        var excluded = request.ExcludedDefenderIds;
        var candidates = new List<MonsterInstance>();
        foreach (var m in _monsterService.Monsters)
        {
            if (m.State != MonsterState.Alive || m.DepthLevel != request.DepthLevel)
                continue;
            if (request.PlayerDungeonIndex >= 0 && m.DungeonIndex != request.PlayerDungeonIndex)
                continue;
            if (excluded != null && excluded.Contains(m.Id))
                continue;
            candidates.Add(m);
        }
        return candidates;
    }

    private static bool VerticalContactPlayerAttack(
        CreatureEntity attacker,
        CreatureEntity defender,
        PlayerMeleeAttackRequest request)
    {
        var atkProfile = CreatureHeightProfile.FromParts(attacker.BodyParts);
        var defProfile = CreatureHeightProfile.FromParts(defender.BodyParts);
        var reachM = request.WeaponReachTiles * WorldLayoutConstants.DefinitionMetresPerWorldTile;
        var (aMin, aMax) = AttackVerticalRangeCalculator.ComputeAttackVerticalIntervalMetres(
            atkProfile, reachM, request.HeightAim, request.Posture);
        return AttackVerticalRangeCalculator.IntervalsOverlap(aMin, aMax, defProfile.BodyMinMetres, defProfile.BodyMaxMetres);
    }

    private static bool VerticalContactMonsterAttack(
        CreatureEntity attacker,
        CreatureEntity defender,
        float weaponReachTiles,
        AttackHeightAim aim,
        PostureModifier posture)
    {
        var atkProfile = CreatureHeightProfile.FromParts(attacker.BodyParts);
        var defProfile = CreatureHeightProfile.FromParts(defender.BodyParts);
        var reachM = weaponReachTiles * WorldLayoutConstants.DefinitionMetresPerWorldTile;
        var (aMin, aMax) = AttackVerticalRangeCalculator.ComputeAttackVerticalIntervalMetres(atkProfile, reachM, aim, posture);
        return AttackVerticalRangeCalculator.IntervalsOverlap(aMin, aMax, defProfile.BodyMinMetres, defProfile.BodyMaxMetres);
    }

    /// <summary>
    /// Weapon hitboxes for the current player melee request when a weapon is equipped; otherwise empty.
    /// </summary>
    private IReadOnlyList<MeleeWeaponPartHitbox> BuildPlayerRequestWeaponHitboxes(PlayerMeleeAttackRequest request)
    {
        var attacker = request.Attacker;
        var weapon = _monsterService.GetEquippedWeapon(attacker);
        if (weapon is null)
            return Array.Empty<MeleeWeaponPartHitbox>();

        var originX = request.WeaponOriginWorldX ?? request.PlayerAbsX;
        var originY = request.WeaponOriginWorldY ?? request.PlayerAbsY;
        var reachTiles = request.WeaponReachTiles > 0f
            ? request.WeaponReachTiles
            : _monsterService.GetWeaponReach(attacker);
        return BuildWeaponHitboxes(
            attacker,
            weapon,
            originX,
            originY,
            request.AttackerFacingRadians,
            reachTiles,
            request.SwingShape,
            request.ShapeGeometry);
    }

    /// <summary>
    /// Updates <see cref="LastMeleeHitboxDebugSnapshot"/> from live monster positions and optional
    /// equipped weapon geometry (no LOS or combat rolls).
    /// </summary>
    /// <param name="weaponHitboxes">When non-null, reused for the snapshot (same list as hit resolution).</param>
    private void UpdatePlayerMeleeHitboxDebugSnapshot(
        PlayerMeleeAttackRequest request,
        List<MonsterInstance> candidates,
        IReadOnlyList<MeleeWeaponPartHitbox>? weaponHitboxes)
    {
        var hitboxes = weaponHitboxes ?? BuildPlayerRequestWeaponHitboxes(request);

        var bodyBoxes = new List<MeleeBodyHitbox>(candidates.Count);
        var contactedIds = new List<EntityId>();
        foreach (var monster in candidates)
        {
            var body = BuildCreatureBodyHitbox(monster, monster.X, monster.Y, monster.FacingAngle);
            bodyBoxes.Add(body);
            if (hitboxes.Count > 0 && TrySelectContactedWeaponPart(hitboxes, body).HasValue)
                contactedIds.Add(monster.Id);
        }

        LastMeleeHitboxDebugSnapshot = BuildSnapshot(
            request.DepthLevel,
            request.PlayerDungeonIndex,
            hitboxes,
            bodyBoxes,
            contactedIds);
    }

    private IReadOnlyList<MeleeWeaponPartHitbox> BuildWeaponHitboxes(
        CreatureEntity attacker,
        ItemInstance weapon,
        float attackerX,
        float attackerY,
        float attackerFacingRadians,
        float weaponReachTiles,
        MeleeSwingShape shape,
        MeleeShapeGeometry geometry)
    {
        if (weaponReachTiles <= 0f)
            throw new InvalidOperationException($"Creature '{attacker.Name}' (Id={attacker.Id}) produced invalid weapon reach '{weaponReachTiles}'.");
        return WeaponMeleeHitboxBuilder.BuildFromWeaponParts(
            weapon,
            attackerX,
            attackerY,
            attackerFacingRadians,
            weaponReachTiles,
            shape,
            geometry,
            _monsterService.Definitions);
    }

    private static MeleeBodyHitbox BuildCreatureBodyHitbox(CreatureEntity creature, float centerX, float centerY, float facingRadians)
    {
        var (halfW, halfD) = TorsoCollisionBounds.GetHalfExtentsOrFallback(creature);
        return new MeleeBodyHitbox(creature.Id, centerX, centerY, halfW, halfD, facingRadians);
    }

    private static EntityId? TrySelectContactedWeaponPart(IReadOnlyList<MeleeWeaponPartHitbox> weaponHitboxes, MeleeBodyHitbox defenderBody)
    {
        EntityId? bestPart = null;
        var bestImpact = float.MinValue;
        var bestDistSq = float.MaxValue;
        for (var i = 0; i < weaponHitboxes.Count; i++)
        {
            var part = weaponHitboxes[i];
            if (!ObbCollision2D.Intersects(
                    part.CenterX,
                    part.CenterY,
                    part.HalfWidth,
                    part.HalfDepth,
                    part.RotationRadians,
                    defenderBody.CenterX,
                    defenderBody.CenterY,
                    defenderBody.HalfWidth,
                    defenderBody.HalfDepth,
                    defenderBody.RotationRadians))
                continue;

            var dx = defenderBody.CenterX - part.CenterX;
            var dy = defenderBody.CenterY - part.CenterY;
            var distSq = dx * dx + dy * dy;

            if (part.ImpactScore > bestImpact ||
                (MathF.Abs(part.ImpactScore - bestImpact) < 0.0001f && distSq < bestDistSq) ||
                (MathF.Abs(part.ImpactScore - bestImpact) < 0.0001f &&
                 MathF.Abs(distSq - bestDistSq) < 0.0001f &&
                 (!bestPart.HasValue || part.PartId.Value.CompareTo(bestPart.Value.Value) < 0)))
            {
                bestPart = part.PartId;
                bestImpact = part.ImpactScore;
                bestDistSq = distSq;
            }
        }

        return bestPart;
    }

    private static int CompareDefenderOrder(
        float attackerX,
        float attackerY,
        EntityId aId,
        float ax,
        float ay,
        EntityId bId,
        float bx,
        float by)
    {
        var adx = ax - attackerX;
        var ady = ay - attackerY;
        var bdx = bx - attackerX;
        var bdy = by - attackerY;
        var aDistSq = adx * adx + ady * ady;
        var bDistSq = bdx * bdx + bdy * bdy;
        var cmp = aDistSq.CompareTo(bDistSq);
        if (cmp != 0)
            return cmp;
        return aId.Value.CompareTo(bId.Value);
    }

    private CombatAttackResult BuildAndScaleAttack(CreatureEntity attacker, StatModifierSet injuryMods, EntityId contactedPartId)
    {
        var built = _monsterService.BuildCreatureAttackForContactPart(attacker, contactedPartId)
            ?? throw new InvalidOperationException($"Creature '{attacker.Name}' (Id={attacker.Id}) has no valid attack for contacted part '{contactedPartId}'.");
        var scaled = ScaleWeaponAttackForInjury(built, injuryMods.StrengthMultiplier)
            ?? throw new InvalidOperationException($"Creature '{attacker.Name}' (Id={attacker.Id}) produced a null scaled attack after injury scaling.");
        return scaled;
    }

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
        return MonsterAI.IsLosBlocked(attackerX, attackerY, defenderX, defenderY, geometry, attackerAbsZ, doors: doors);
    }

    private bool RollMeleeHitSucceeded(CreatureEntity attacker, CreatureEntity defender, StatModifierSet injuryMods)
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

    private CombatHitOutcome ExecuteMeleeCombatPipeline(CreatureEntity attacker, CreatureEntity defender, CombatAttackResult scaledAttack)
    {
        var speciesDef = ResolveDefenderSpecies(defender);
        var target = new CombatTarget { Target = defender, Attack = scaledAttack.Attack };
        var source = CombatSource.FromCreature(attacker.Id, attacker.Name);
        return _combatService.ResolveCombat(
            target,
            source,
            speciesDef,
            (EntityId?)scaledAttack.WeaponId,
            (EntityId?)scaledAttack.ContactPartId,
            weaponWielder: attacker);
    }

    private SpeciesDefinition? ResolveDefenderSpecies(CreatureEntity defender)
    {
        if (string.IsNullOrEmpty(defender.SpeciesId))
            return null;
        return _speciesStore.HasSpecies(defender.SpeciesId) ? _speciesStore.GetSpecies(defender.SpeciesId) : null;
    }

    private PostPipelineResult ApplyPostPipelineEffects(
        CreatureEntity attacker,
        CreatureEntity defender,
        CombatHitOutcome outcome,
        float defenderWorldX,
        float defenderWorldY,
        int depthLevel,
        int dungeonIndex,
        float attackerX,
        float attackerY)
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

    private void BridgeSeveranceForDefender(CreatureEntity defender, CombatHitOutcome outcome)
    {
        if (outcome.Severance is not { } severanceReport)
            return;

        defender.ClearRecentlySeveredParts();
        var primaryMaterialId = ResolveSpeciesDefaultMaterialId(defender.SpeciesId);
        var limbInfo = severanceReport.ToSeveredLimbInfo(
            outcome.DamageAfterArmour, defender.SpeciesId, primaryMaterialId);
        defender.InjectSeveredPart(limbInfo);
    }

    private string ResolveSpeciesDefaultMaterialId(string speciesId)
    {
        if (string.IsNullOrWhiteSpace(speciesId))
            return string.Empty;

        var speciesDef = _speciesStore.HasSpecies(speciesId) ? _speciesStore.GetSpecies(speciesId) : null;
        return speciesDef?.DefaultBodyMaterialId.Value ?? string.Empty;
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

    private static MeleeHitboxDebugSnapshot BuildSnapshot(
        int depthLevel,
        int dungeonIndex,
        IReadOnlyList<MeleeWeaponPartHitbox> weaponHitboxes,
        IReadOnlyList<MeleeBodyHitbox> defenderHitboxes,
        IReadOnlyList<EntityId> contactedDefenders)
    {
        return new MeleeHitboxDebugSnapshot
        {
            DepthLevel = depthLevel,
            DungeonIndex = dungeonIndex,
            WeaponPartHitboxes = weaponHitboxes,
            DefenderBodyHitboxes = defenderHitboxes,
            ContactedDefenderIds = contactedDefenders
        };
    }

    private readonly record struct ContactedMonster(MonsterInstance Monster, EntityId ContactedWeaponPartId);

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
