using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

public sealed class CompactCombatConditionSnapshotBuilder
{
    private readonly ItemStorageService? _itemStorage;
    private readonly IDefinitionStore? _definitionStore;
    private readonly InjuryEffectService? _injuryEffectService;
    private readonly IInjuryEffectDefinitionService? _injuryDefService;

    public CompactCombatConditionSnapshotBuilder(
        ItemStorageService? itemStorage = null,
        InjuryEffectService? injuryEffectService = null,
        IInjuryEffectDefinitionService? injuryDefService = null,
        IDefinitionStore? definitionStore = null)
    {
        _itemStorage = itemStorage;
        _injuryEffectService = injuryEffectService;
        _injuryDefService = injuryDefService;
        _definitionStore = definitionStore;
    }

    public CompactCombatConditionSnapshot Build(
        CreatureEntity creature,
        CombatHitOutcome? recentHit,
        SpeciesDefinition? speciesDefinition = null)
    {
        ArgumentNullException.ThrowIfNull(creature);

        var bodyEntries = BuildBodyPartStates(creature, recentHit, speciesDefinition);
        var bodyById = new Dictionary<Guid, CompactBodyPartStateSnapshot>(bodyEntries.Count);
        foreach (var entry in bodyEntries)
            bodyById[entry.BodyPartId.Value] = entry;

        var blood = BuildBlood(creature);
        var internalWarnings = BuildInternalWarnings(creature, speciesDefinition, blood);
        var fatality = BuildFatality(creature);
        var (penalties, specialEffects) = BuildActiveEffects(creature);

        return new CompactCombatConditionSnapshot
        {
            Blood = blood,
            RecentHit = BuildRecentHit(recentHit, bodyById),
            BodyPartStates = bodyEntries,
            InternalWarnings = internalWarnings,
            ActivePenalties = penalties,
            ActiveSpecialEffects = specialEffects,
            Fatality = fatality
        };
    }

    private static CompactBloodSnapshot BuildBlood(CreatureEntity creature)
    {
        var current = creature.Blood.CurrentVolume;
        var total = creature.Blood.TotalVolume;
        var ratio = total > 0.0 ? current / total : 0.0;
        var bleedRate = creature.TotalBleedRate;

        CompactBloodLossState state;
        if (creature.Blood.IsLethalLoss || ratio <= 0.15 || bleedRate >= 0.07)
            state = CompactBloodLossState.CriticalLoss;
        else if (bleedRate >= 0.03)
            state = CompactBloodLossState.LosingQuickly;
        else if (bleedRate >= 0.01)
            state = CompactBloodLossState.LosingModerately;
        else if (bleedRate > 0.0001)
            state = CompactBloodLossState.LosingSlowly;
        else
            state = CompactBloodLossState.Stable;

        return new CompactBloodSnapshot
        {
            CurrentBloodLitres = current,
            TotalBloodLitres = total,
            BloodRatio = ratio,
            TotalBleedRateLitresPerSec = bleedRate,
            BloodLossState = state
        };
    }

    private List<CompactBodyPartStateSnapshot> BuildBodyPartStates(
        CreatureEntity creature,
        CombatHitOutcome? recentHit,
        SpeciesDefinition? speciesDefinition)
    {
        var entries = new List<CompactBodyPartStateSnapshot>();
        var externalParts = creature.BodyParts
            .Where(p => !p.IsOrgan)
            .OrderBy(p => (int)p.PartType)
            .ThenBy(p => p.SideIndex)
            .ThenBy(p => p.ComponentId.Value)
            .ToList();

        var grouped = externalParts
            .GroupBy(p => (p.PartType, p.SideIndex))
            .ToDictionary(g => g.Key, g => g.ToList());

        foreach (var group in grouped.Values)
        {
            for (var i = 0; i < group.Count; i++)
            {
                var part = group[i];
                var wasRecentlyHit = recentHit?.HitBodyPart?.ComponentId == part.ComponentId;
                var armourLayers = BuildArmourLayers(part);
                var armour = EvaluateBodyPartArmour(part);
                var hasArmour = armourLayers.Count > 0 && armourLayers.Any(l => !l.IsDestroyed);
                var linkedOrgans = BuildLinkedOrganStates(creature, part, speciesDefinition);
                var isDetachedByChain = IsDetachedBySeveranceChain(creature.BodyParts, part);
                entries.Add(new CompactBodyPartStateSnapshot
                {
                    BodyPartId = part.ComponentId,
                    PartType = part.PartType,
                    SideIndex = part.SideIndex,
                    InstanceOrdinalWithinType = i,
                    DisplayName = BuildDisplayName(part, group.Count, externalParts),
                    IsPresent = !isDetachedByChain,
                    IsSevered = isDetachedByChain,
                    HasArmour = hasArmour,
                    ArmourState = armour.State,
                    ArmourDurabilityRemaining = armour.Remaining,
                    ArmourDurabilityMax = armour.Max,
                    WorstVisibleWoundState = ResolveVisibleWoundState(part),
                    WasRecentlyHit = wasRecentlyHit,
                    BleedRate = part.ActiveBleedRate,
                    IsClickable = true,
                    LinkedOrgans = linkedOrgans,
                    ArmourLayers = armourLayers
                });
            }
        }

        return entries
            .OrderBy(e => (int)e.PartType)
            .ThenBy(e => e.SideIndex)
            .ThenBy(e => e.InstanceOrdinalWithinType)
            .ThenBy(e => e.BodyPartId.Value)
            .ToList();
    }

    private static List<CompactLinkedOrganSnapshot> BuildLinkedOrganStates(
        CreatureEntity creature,
        BodyPartComponent externalPart,
        SpeciesDefinition? speciesDefinition)
    {
        var organsById = new Dictionary<Guid, BodyPartComponent>();
        foreach (var part in creature.BodyParts)
            organsById[part.ComponentId.Value] = part;

        var result = new List<CompactLinkedOrganSnapshot>();
        foreach (var organId in externalPart.ChildOrganIds)
        {
            if (!organsById.TryGetValue(organId, out var organ) || !organ.IsOrgan)
                continue;

            var (severity, label) = ResolveOrganSeverity(organ, speciesDefinition);
            result.Add(new CompactLinkedOrganSnapshot
            {
                OrganBodyPartId = organ.ComponentId,
                OrganType = string.IsNullOrWhiteSpace(organ.OrganType) ? organ.PartType.ToString() : organ.OrganType!,
                OrganHealth = organ.OrganHealth,
                Severity = severity,
                StateLabel = label
            });
        }

        return result;
    }

    private CompactRecentHitSnapshot BuildRecentHit(
        CombatHitOutcome? recentHit,
        IReadOnlyDictionary<Guid, CompactBodyPartStateSnapshot> bodyById)
    {
        if (recentHit is null)
        {
            return new CompactRecentHitSnapshot
            {
                HasRecentHit = false,
                LastHitResult = CompactRecentHitResult.Miss,
                LastHitBodyPart = "-",
                LastArmourPartialCoverageBypassed = false
            };
        }

        var result = ClassifyRecentHitResult(recentHit);
        string displayName;
        var hitPartId = recentHit.HitBodyPart?.ComponentId;
        if (hitPartId.HasValue && bodyById.TryGetValue(hitPartId.Value.Value, out var state))
            displayName = state.DisplayName;
        else if (recentHit.HitBodyPart is { } hitPart)
            displayName = hitPart.PartType.ToString();
        else
            displayName = "-";

        var organLabels = new List<string>();
        foreach (var organ in recentHit.OrgansHit)
        {
            var label = string.IsNullOrWhiteSpace(organ.OrganType)
                ? organ.PartType.ToString()
                : organ.OrganType!;
            organLabels.Add(label);
        }

        var specialEffects = new List<string>();
        foreach (var effect in recentHit.InjuryEffectsTriggered)
        {
            if (!string.IsNullOrWhiteSpace(effect.SpecialEffect))
                specialEffects.Add(effect.SpecialEffect!);
        }

        string armourOutcome;
        if (result == CompactRecentHitResult.Blocked)
            armourOutcome = "Blocked";
        else if (recentHit.ArmourBreakEntries.Count > 0)
            armourOutcome = "Armour Broken";
        else if (recentHit.StrikeLanded)
            armourOutcome = "Penetrated";
        else
            armourOutcome = "None";

        var armourBypassed = recentHit.ArmourPartialCoverageBypassCount > 0;
        if (armourBypassed && recentHit.StrikeLanded && result != CompactRecentHitResult.Blocked)
            armourOutcome += " (partial bypass)";

        return new CompactRecentHitSnapshot
        {
            HasRecentHit = true,
            LastHitResult = result,
            LastHitBodyPartId = hitPartId,
            LastHitBodyPart = displayName,
            LastDamageAfterArmour = recentHit.DamageAfterArmour,
            LastWoundSeverity = recentHit.WoundSeverityResult,
            LastBleedDelta = recentHit.BleedRateChange,
            LastOrgansHit = organLabels,
            LastArmourOutcome = armourOutcome,
            LastArmourPartialCoverageBypassed = armourBypassed,
            LastSeveranceTriggered = recentHit.Severance is not null
                || recentHit.WoundSeverityResult == WoundSeverity.Severed,
            LastSpecialEffectsTriggered = specialEffects
        };
    }

    private static CompactRecentHitResult ClassifyRecentHitResult(CombatHitOutcome hit)
    {
        if (!hit.StrikeLanded)
            return CompactRecentHitResult.Miss;
        if (hit.IsLethal)
            return CompactRecentHitResult.Fatal;
        if (hit.Severance is not null || hit.WoundSeverityResult == WoundSeverity.Severed)
            return CompactRecentHitResult.Severed;
        if (hit.DamageAfterArmour <= 0.0)
            return CompactRecentHitResult.Blocked;
        return CompactRecentHitResult.Hit;
    }

    private static CompactBodyPartVisibleState ResolveVisibleWoundState(BodyPartComponent part)
    {
        if (part.IsSevered)
            return CompactBodyPartVisibleState.Severed;

        return part.CurrentWound switch
        {
            WoundSeverity.None => CompactBodyPartVisibleState.Healthy,
            WoundSeverity.Scratch => CompactBodyPartVisibleState.Scratch,
            WoundSeverity.Cut => CompactBodyPartVisibleState.Cut,
            WoundSeverity.DeepWound => CompactBodyPartVisibleState.DeepWound,
            WoundSeverity.Severed => CompactBodyPartVisibleState.Severed,
            _ => CompactBodyPartVisibleState.Healthy
        };
    }

    private static bool IsDetachedBySeveranceChain(
        IReadOnlyList<BodyPartComponent> allParts,
        BodyPartComponent part)
    {
        if (part.IsSevered)
            return true;

        var parentType = BodyPartHierarchyRules.GetParentType(part.PartType);
        while (parentType.HasValue)
        {
            for (var i = 0; i < allParts.Count; i++)
            {
                var parent = allParts[i];
                if (parent.IsOrgan)
                    continue;
                if (parent.PartType == parentType.Value && parent.SideIndex == part.SideIndex && parent.IsSevered)
                    return true;
            }
            parentType = BodyPartHierarchyRules.GetParentType(parentType.Value);
        }

        return false;
    }

    private readonly record struct BodyPartArmourEvaluation(
        CompactArmourState State,
        double? Remaining,
        double? Max);

    /// <summary>
    /// Enumerates armour coverage rows for this body part in inner-to-outer order (matches combat layer collection order).
    /// </summary>
    private IEnumerable<(WornItemEntry Worn, ItemInstance Item, ArmourPartCoverage Coverage)> EnumerateBodyPartArmourCoverages(
        BodyPartComponent part)
    {
        foreach (var worn in part.WornItems.OrderBy(w => w.LayerIndex))
        {
            var item = _itemStorage?.GetItem(worn.ItemId);
            if (item?.ArmourCoverage is null)
                continue;

            var matchedThisWorn = false;
            foreach (var coverage in item.ArmourCoverage)
            {
                if (coverage.BodyPartId != part.ComponentId || coverage.ItemPartId != worn.ItemPartId)
                    continue;
                matchedThisWorn = true;
                yield return (worn, item, coverage);
            }

            // Legacy saves: WornItemEntry used ItemId as ItemPartId; coverage uses root part id.
            if (matchedThisWorn)
                continue;

            foreach (var coverage in item.ArmourCoverage)
            {
                if (coverage.BodyPartId != part.ComponentId)
                    continue;
                yield return (worn, item, coverage);
            }
        }
    }

    private IReadOnlyList<CompactArmourLayerSnapshot> BuildArmourLayers(BodyPartComponent part)
    {
        var list = new List<CompactArmourLayerSnapshot>();
        foreach (var (worn, item, coverage) in EnumerateBodyPartArmourCoverages(part))
        {
            string? partName = null;
            string? spritePath = null;
            if (_definitionStore is not null &&
                item.Parts.TryGetValue(coverage.ItemPartId, out var partInst) &&
                _definitionStore.TryGetPart(partInst.DefinitionId, out var partDef))
            {
                partName = partDef.DisplayName;
                spritePath = ItemPartFlatSpritePathResolver.ResolveSpriteAssetPath(partDef, partInst, _definitionStore);
            }

            var maxD = Math.Max(coverage.MaxDurability, 0f);
            var ratio = maxD > 0f ? Math.Clamp(coverage.Durability / maxD, 0f, 1f) : 0f;
            list.Add(new CompactArmourLayerSnapshot
            {
                LayerIndex = worn.LayerIndex,
                MaterialCategory = worn.MaterialCategory,
                PartDisplayName = partName,
                SpriteAssetPath = spritePath,
                DurabilityRatio = ratio,
                IsDestroyed = coverage.IsDestroyed
            });
        }

        return list;
    }

    private BodyPartArmourEvaluation EvaluateBodyPartArmour(BodyPartComponent part)
    {
        if (part.WornItems.Count == 0)
            return new BodyPartArmourEvaluation(CompactArmourState.Absent, null, null);

        var hasCoverage = false;
        double maxDurability = 0.0;
        double currentDurability = 0.0;

        foreach (var (_, _, coverage) in EnumerateBodyPartArmourCoverages(part))
        {
            hasCoverage = true;
            maxDurability += Math.Max(coverage.MaxDurability, 0.0f);
            currentDurability += Math.Max(coverage.Durability, 0.0f);
        }

        if (!hasCoverage)
            return new BodyPartArmourEvaluation(CompactArmourState.Absent, null, null);
        if (maxDurability <= 0.0)
            return new BodyPartArmourEvaluation(CompactArmourState.Destroyed, currentDurability, maxDurability);

        var ratio = currentDurability / maxDurability;
        CompactArmourState state;
        if (ratio <= 0.0)
            state = CompactArmourState.Destroyed;
        else if (ratio <= 0.25)
            state = CompactArmourState.Broken;
        else if (ratio <= 0.6)
            state = CompactArmourState.Damaged;
        else
            state = CompactArmourState.Intact;

        return new BodyPartArmourEvaluation(state, currentDurability, maxDurability);
    }

    private static string BuildDisplayName(
        BodyPartComponent part,
        int countWithinSide,
        IReadOnlyList<BodyPartComponent> allExternalParts)
    {
        var hasOtherSides = allExternalParts.Any(p =>
            p.PartType == part.PartType && p.SideIndex != part.SideIndex);
        var sidePrefix = GetSidePrefix(part.SideIndex, hasOtherSides);
        var baseName = part.PartType.ToString();
        var baseDisplay = string.IsNullOrEmpty(sidePrefix)
            ? baseName
            : string.Create(CultureInfo.InvariantCulture, $"{sidePrefix} {baseName}");

        if (countWithinSide <= 1)
            return baseDisplay;

        var position = allExternalParts
            .Where(p => p.PartType == part.PartType && p.SideIndex == part.SideIndex)
            .OrderBy(p => p.ComponentId.Value)
            .Select((p, idx) => new { p.ComponentId, Index = idx + 1 })
            .First(x => x.ComponentId == part.ComponentId)
            .Index;

        return string.Create(CultureInfo.InvariantCulture, $"{baseDisplay} {position}");
    }

    private static string GetSidePrefix(int sideIndex, bool include)
    {
        if (!include)
            return string.Empty;
        return sideIndex switch
        {
            0 => "Left",
            1 => "Right",
            _ => string.Create(CultureInfo.InvariantCulture, $"Side {sideIndex + 1}")
        };
    }

    private static (CompactInternalWarningSeverity Severity, string Label) ResolveOrganSeverity(
        BodyPartComponent organPart,
        SpeciesDefinition? speciesDefinition)
    {
        var health = organPart.OrganHealth ?? 1f;
        var organType = string.IsNullOrWhiteSpace(organPart.OrganType)
            ? organPart.PartType.ToString()
            : organPart.OrganType!;

        OrganDefinition? organDef = null;
        if (speciesDefinition?.Organs is not null)
        {
            organDef = speciesDefinition.Organs.FirstOrDefault(o =>
                string.Equals(o.OrganType.ToString(), organType, StringComparison.OrdinalIgnoreCase));
        }

        if (health <= 0f)
            return (organDef?.IsVital == true ? CompactInternalWarningSeverity.Fatal : CompactInternalWarningSeverity.Critical, "Destroyed");

        var failureMax = organDef?.FailureOrganHealthMax ?? 0.35f;
        if (health <= failureMax)
            return (organDef?.IsVital == true ? CompactInternalWarningSeverity.Critical : CompactInternalWarningSeverity.High, "Failing");

        if (health < 0.999f)
            return (CompactInternalWarningSeverity.Medium, "Damaged");

        return (CompactInternalWarningSeverity.Low, "Healthy");
    }

    private static IReadOnlyList<CompactInternalWarningSnapshot> BuildInternalWarnings(
        CreatureEntity creature,
        SpeciesDefinition? speciesDefinition,
        CompactBloodSnapshot blood)
    {
        var warnings = new List<CompactInternalWarningSnapshot>();

        foreach (var part in creature.BodyParts)
        {
            if (!part.IsOrgan)
                continue;

            var (severity, label) = ResolveOrganSeverity(part, speciesDefinition);
            if (label == "Healthy")
                continue;

            var organType = string.IsNullOrWhiteSpace(part.OrganType) ? part.PartType.ToString() : part.OrganType!;
            warnings.Add(new CompactInternalWarningSnapshot
            {
                Label = string.Create(CultureInfo.InvariantCulture, $"{organType}: {label}"),
                Severity = severity,
                Countdown = string.Empty,
                SortPriority = PriorityForSeverity(severity)
            });
        }

        var timers = creature.DeathState?.ActiveTimers;
        if (timers is not null)
        {
            foreach (var timer in timers)
            {
                warnings.Add(new CompactInternalWarningSnapshot
                {
                    Label = string.Create(CultureInfo.InvariantCulture, $"{timer.OrganType}: {timer.Cause}"),
                    Severity = CompactInternalWarningSeverity.Fatal,
                    Countdown = string.Create(CultureInfo.InvariantCulture, $"{Math.Max(0.0, timer.RemainingGameSeconds):F1}s"),
                    SortPriority = 1000
                });
            }
        }

        if (blood.BloodLossState == CompactBloodLossState.CriticalLoss)
        {
            warnings.Add(new CompactInternalWarningSnapshot
            {
                Label = "Severe blood loss",
                Severity = CompactInternalWarningSeverity.Critical,
                Countdown = string.Empty,
                SortPriority = 850
            });
        }

        return warnings
            .OrderByDescending(w => w.SortPriority)
            .ThenByDescending(w => (int)w.Severity)
            .ThenBy(w => w.Label, StringComparer.Ordinal)
            .ToList();
    }

    private static int PriorityForSeverity(CompactInternalWarningSeverity severity)
    {
        return severity switch
        {
            CompactInternalWarningSeverity.Fatal => 900,
            CompactInternalWarningSeverity.Critical => 700,
            CompactInternalWarningSeverity.High => 500,
            CompactInternalWarningSeverity.Medium => 300,
            _ => 100
        };
    }

    private (IReadOnlyList<string> penalties, IReadOnlyList<string> specialEffects) BuildActiveEffects(CreatureEntity creature)
    {
        var penalties = new List<string>();
        var specials = new HashSet<string>(StringComparer.Ordinal);

        if (_injuryEffectService is not null && _injuryDefService is not null)
        {
            var definition = _injuryDefService.GetDefinition(creature.SpeciesId);
            var modifiers = _injuryEffectService.ComputeEffects(creature, definition);
            var activeEffects = _injuryEffectService.ComputeActiveEffects(creature, definition);

            AddMultiplierPenalty(penalties, "Speed Reduced", modifiers.SpeedMultiplier);
            AddMultiplierPenalty(penalties, "Strength Reduced", modifiers.StrengthMultiplier);
            AddMultiplierPenalty(penalties, "Accuracy Reduced", modifiers.AccuracyMultiplier);
            AddMultiplierPenalty(penalties, "Awareness Reduced", modifiers.AwarenessMultiplier);
            AddMultiplierPenalty(penalties, "Attack Speed Reduced", modifiers.AttackSpeedMultiplier);

            foreach (var effect in modifiers.SpecialEffects)
            {
                if (!string.IsNullOrWhiteSpace(effect))
                    specials.Add(effect);
            }

            foreach (var effect in activeEffects)
            {
                if (!string.IsNullOrWhiteSpace(effect.SpecialEffect))
                    specials.Add(effect.SpecialEffect!);
            }
        }

        if (creature.TotalBleedRate > 0.0)
            penalties.Add("Heavy Bleeding");
        if (creature.Blood.IsLethalLoss)
            penalties.Add("Fatal Blood Loss");

        return (penalties.Distinct(StringComparer.Ordinal).ToList(), specials.ToList());
    }

    private static void AddMultiplierPenalty(List<string> penalties, string label, double multiplier)
    {
        if (multiplier >= 0.999)
            return;

        var percent = Math.Clamp(multiplier * 100.0, 0.0, 100.0);
        penalties.Add(string.Create(CultureInfo.InvariantCulture, $"{label} ({percent:F0}%)"));
    }

    private static CompactFatalitySnapshot BuildFatality(CreatureEntity creature)
    {
        var timers = new List<CompactDeathTimerSnapshot>();
        if (creature.DeathState?.ActiveTimers is { Count: > 0 } deathTimers)
        {
            foreach (var timer in deathTimers)
            {
                timers.Add(new CompactDeathTimerSnapshot
                {
                    OrganType = timer.OrganType,
                    Cause = timer.Cause,
                    RemainingGameSeconds = timer.RemainingGameSeconds,
                    IsPaused = timer.IsPaused
                });
            }
        }

        var hasTimers = timers.Count > 0;
        return new CompactFatalitySnapshot
        {
            HasActiveDeathTimers = hasTimers,
            DeathTimers = timers,
            IsDying = hasTimers && !creature.IsDead,
            IsDead = creature.IsDead
        };
    }
}
