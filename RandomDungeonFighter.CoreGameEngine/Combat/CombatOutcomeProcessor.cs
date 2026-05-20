using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services.Characters;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.CoreGameEngine.Services.World;
using RandomDungeonFighter.CoreGameEngine.Services.Time;
using RandomDungeonFighter.CoreGameEngine.Services.Persistence;
using RandomDungeonFighter.CoreGameEngine.Services.Stamina;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Consumes <see cref="DamageReport"/> and performs ALL side effects.
/// Supports single and batch processing. Batch mode consolidates UI events.
/// <para>
/// Side effects: armour durability, scrap creation, wound application,
/// death timers, UI events, severance delegation.
/// </para>
/// </summary>
public sealed class CombatOutcomeProcessor
{
    private readonly SeveranceService _severanceService;
    private readonly EquipService _equipService;
    private readonly CriticalInjuryService _criticalInjuryService;
    private readonly ItemStorageService? _itemStorage;
    public WorldDropService? WorldDropService { get; set; }
    public Func<CreatureEntity, DropActorContext>? ResolveDropContext { get; set; }
    public Func<PlacedLocationContext>? ResolveDropLocation { get; set; }

    public CombatOutcomeProcessor(
        SeveranceService severanceService,
        EquipService equipService,
        CriticalInjuryService criticalInjuryService,
        ItemStorageService? itemStorage = null)
    {
        _severanceService = severanceService;
        _equipService = equipService;
        _criticalInjuryService = criticalInjuryService;
        _itemStorage = itemStorage;
    }

    /// <summary>
    /// Processes a single damage report, applying all side effects to the target creature.
    /// </summary>
    /// <param name="target">The creature that was damaged.</param>
    /// <param name="report">The damage report from the pipeline.</param>
    /// <param name="source">Who/what caused the damage (for attribution).</param>
    /// <param name="speciesDefinition">Species definition for severance bleed rates.</param>
    /// <returns>Severance report if severance occurred, null otherwise.</returns>
    public SeveranceReport? ProcessOutcome(
        CreatureEntity target,
        DamageReport report,
        CombatSource source,
        SpeciesDefinition? speciesDefinition = null)
    {
        if (report.HitBodyPart == null)
            return null;

        // Apply armour durability changes (single owner — not applied in the pipeline)
        ApplyArmourDurability(target, report);

        // Handle lethal conditions (no-op if pipeline critical injury already committed death)
        if (report.IsLethal)
            _ = target.TryCommitDeath($"Killed by {source.AttackerName}", clearActiveDeathTimers: true);

        // Delegate severance when this hit classified as severing and the part is not
        // already severed from a prior resolution (e.g. second batched report).
        SeveranceReport? severanceReport = null;
        if (report.WoundSeverityResult == WoundSeverity.Severed &&
            !report.HitBodyPart.IsSevered)
        {
            severanceReport = _severanceService.ProcessSeverance(
                target, report.HitBodyPart, speciesDefinition);

            // Organs may be destroyed during severance after the pipeline's death check ran.
            if (severanceReport is not null)
            {
                _ = _criticalInjuryService.CheckDeathConditions(target, speciesDefinition);
                if (target.IsDead)
                    report.IsLethal = true;
            }
        }

        return severanceReport;
    }

    /// <summary>
    /// Processes a batch of damage reports against a single target.
    /// Consolidates UI events: single status update, summary log, batched notifications.
    /// </summary>
    /// <param name="target">The creature that was damaged.</param>
    /// <param name="reports">All damage reports from the pipeline for this target.</param>
    /// <param name="source">Who/what caused the damage.</param>
    /// <param name="speciesDefinition">Species definition for severance bleed rates.</param>
    /// <returns>All severance reports from the batch (may be empty).</returns>
    public List<SeveranceReport> ProcessBatch(
        CreatureEntity target,
        List<DamageReport> reports,
        CombatSource source,
        SpeciesDefinition? speciesDefinition = null)
    {
        var severanceReports = new List<SeveranceReport>();

        foreach (var report in reports)
        {
            var severance = ProcessOutcome(target, report, source, speciesDefinition);
            if (severance != null)
                severanceReports.Add(severance);
        }

        return severanceReports;
    }

    /// <summary>
    /// Single owner for armour row durability: applies <see cref="DamageReport.ArmourDurabilityDeltas"/>
    /// to item instances in <see cref="ItemStorageService"/>. The pipeline only computes deltas and breaks.
    /// </summary>
    private void ApplyArmourDurability(CreatureEntity target, DamageReport report)
    {
        if (_itemStorage is null || report.ArmourDurabilityDeltas.Count == 0)
            return;

        var touchedItems = new HashSet<EntityId>();
        foreach (var delta in report.ArmourDurabilityDeltas)
        {
            touchedItems.Add(delta.ArmourItemId);
            var item = _itemStorage.GetItem(delta.ArmourItemId);
            if (item?.ArmourCoverage == null)
                continue;

            foreach (var cov in item.ArmourCoverage)
            {
                if (cov.ItemPartId != delta.ItemPartId || cov.BodyPartId != delta.BodyPartId)
                    continue;

                cov.Durability = Math.Max(0f, cov.Durability - delta.DurabilityLoss);
                break;
            }
        }

        foreach (var breakEntry in report.ArmourBreakEntries)
            touchedItems.Add(breakEntry.ArmourItemId);

        foreach (var itemId in touchedItems)
        {
            var item = _itemStorage.GetItem(itemId);
            if (item?.ArmourCoverage is null || item.ArmourCoverage.Count == 0)
                continue;

            var stillProtective = false;
            foreach (var coverage in item.ArmourCoverage)
            {
                if (coverage.Durability > 0f)
                {
                    stillProtective = true;
                    break;
                }
            }

            if (stillProtective)
                continue;

            item.IsScrap = true;
            item.PhysicalLifecycleState = RandomDungeonFighter.CoreGameEngine.Items.Common.LifecycleState.Destroyed;
            item.IsWearable = false;
            foreach (var coverage in item.ArmourCoverage)
                coverage.Durability = 0f;

            var wasWorn = false;
            foreach (var bodyPart in target.BodyParts)
                wasWorn |= bodyPart.RemoveWornItemsByItemId(itemId) > 0;

            if (!wasWorn || WorldDropService is null)
                continue;

            var dropContext = ResolveDropContext?.Invoke(target)
                ?? ResolveDefaultDropContext(target);
            WorldDropService.DropItem(item, dropContext);
        }

        // ArmourBreakEntries remain the resolver's record of parts that reached zero durability
        // for this hit (scrap / UI consume them). Durability application above is authoritative.
    }

    private DropActorContext ResolveDefaultDropContext(CreatureEntity target)
    {
        var location = ResolveDropLocation?.Invoke() ?? PlacedLocationContext.Dungeon;
        if (target is MonsterInstance monster)
        {
            return new DropActorContext(
                monster.X,
                monster.Y,
                monster.DepthLevel,
                monster.DungeonIndex,
                string.IsNullOrWhiteSpace(target.SpeciesId) ? "generic" : target.SpeciesId,
                location);
        }

        return new DropActorContext(
            target.X,
            target.Y,
            (int)MathF.Round(target.Z),
            0,
            string.IsNullOrWhiteSpace(target.SpeciesId) ? "generic" : target.SpeciesId,
            location);
    }
}
