using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Regions;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Processes the cascade effects of a body part severance.
/// 4-step algorithm:
/// 1. Detach worn items (armour to scrap, non-armour survives intact).
/// 2. Destroy child organs (cascades through ChildOrganIds).
/// 3. Apply bleed rate spike (species-specific, data-driven).
/// 4. Create PlacedObject for the severed limb.
/// </summary>
public sealed class SeveranceService
{
    private readonly EquipService _equipService;

    public SeveranceService(EquipService equipService)
    {
        _equipService = equipService;
    }

    /// <summary>
    /// Processes a severance event on the target creature.
    /// </summary>
    /// <param name="target">The creature whose body part was severed.</param>
    /// <param name="severedPart">The body part that was severed.</param>
    /// <param name="speciesDefinition">Species definition for bleed rates.</param>
    /// <returns>A report capturing all severance cascade outcomes, or null if already severed.</returns>
    public SeveranceReport? ProcessSeverance(
        CreatureEntity target,
        BodyPartComponent severedPart,
        SpeciesDefinition? speciesDefinition)
    {
        if (severedPart.IsSevered)
            return null;

        var detachedParts = ResolveDetachedChainParts(target.BodyParts, severedPart);
        var scrapEntries = new List<ScrapEntry>();
        var survivedEntries = new List<WornItemSurvivedEntry>();
        var organsDestroyed = new List<OrganDestroyedEntry>();

        // Step 1: Detach worn items from the full detached chain.
        for (var i = 0; i < detachedParts.Count; i++)
            DetachWornItems(detachedParts[i], scrapEntries, survivedEntries);

        // Step 2: Destroy child organs for all detached external parts.
        for (var i = 0; i < detachedParts.Count; i++)
            DestroyChildOrgans(detachedParts[i], target.BodyParts, speciesDefinition, organsDestroyed);

        // Step 3: Commit species severance bleed only on the primary severed stump.
        var bleedRate = CommitSeveranceBleedToPart(severedPart, speciesDefinition);

        // Step 4: Subtract detached chain blood from creature (that blood is now in detached assembly).
        var limbBlood = 0.0;
        for (var i = 0; i < detachedParts.Count; i++)
            limbBlood += detachedParts[i].BloodVolumeLitres;
        var bloodColor = target.Blood.BloodColorPacked;
        if (limbBlood > 0.0)
            target.Blood.CurrentVolume = Math.Max(0.0, target.Blood.CurrentVolume - limbBlood);

        // Step 5: Create PlacedObject for severed limb
        var placedObject = CreateSeveredLimbPlacedObject(severedPart, detachedParts, target, speciesDefinition);

        // Authoritative commit: pipeline may classify Severed earlier without setting this flag.
        severedPart.IsSevered = true;

        return new SeveranceReport
        {
            SeveredPart = severedPart,
            DetachedParts = detachedParts,
            OrgansDestroyed = organsDestroyed,
            WornItemsAsScrap = scrapEntries,
            SurvivingItems = survivedEntries,
            BleedRateApplied = bleedRate,
            CreatedPlacedObject = placedObject,
            BloodVolumeRemovedLitres = limbBlood,
            BloodColorPacked = bloodColor
        };
    }

    private static List<BodyPartComponent> ResolveDetachedChainParts(
        IReadOnlyList<BodyPartComponent> allParts,
        BodyPartComponent root)
    {
        var detached = new List<BodyPartComponent> { root };
        var pending = new Queue<BodyPartType>();
        pending.Enqueue(root.PartType);

        while (pending.Count > 0)
        {
            var current = pending.Dequeue();
            var children = BodyPartHierarchyRules.GetChildTypes(current);
            for (var i = 0; i < children.Count; i++)
            {
                var childType = children[i];
                for (var p = 0; p < allParts.Count; p++)
                {
                    var part = allParts[p];
                    if (part.IsOrgan || part.IsSevered)
                        continue;
                    if (part.SideIndex != root.SideIndex || part.PartType != childType)
                        continue;
                    if (detached.Any(d => d.ComponentId == part.ComponentId))
                        continue;

                    detached.Add(part);
                }

                pending.Enqueue(childType);
            }
        }

        return detached;
    }

    private void DetachWornItems(
        BodyPartComponent severedPart,
        List<ScrapEntry> scrapEntries,
        List<WornItemSurvivedEntry> survivedEntries)
    {
        if (severedPart.WornItems.Count == 0)
            return;

        // Force-unequip all worn items (bypasses normal unequip order — severance override)
        foreach (var worn in severedPart.WornItems)
        {
            // Armour items become scrap (weight halved)
            // Non-armour items (rings, amulets) survive intact
            bool isArmour = worn.MaterialCategory != null &&
                            worn.MaterialCategory.Length > 0;

            if (isArmour)
            {
                scrapEntries.Add(new ScrapEntry
                {
                    MaterialId = Guid.Empty,
                    ScrapMass = 0.5,
                    IsScrap = true
                });
            }
            else
            {
                survivedEntries.Add(new WornItemSurvivedEntry
                {
                    ItemId = worn.ItemId,
                    ItemName = string.Empty
                });
            }
        }

        // Force clear all worn items on the severed part
        var itemIds = new List<EntityId>(severedPart.WornItems.Count);
        foreach (var worn in severedPart.WornItems)
            itemIds.Add(worn.ItemId);

        foreach (var itemId in itemIds)
            _equipService.ForceUnequip(severedPart, itemId);
    }

    private static void DestroyChildOrgans(
        BodyPartComponent severedPart,
        IReadOnlyList<BodyPartComponent> allParts,
        SpeciesDefinition? speciesDefinition,
        List<OrganDestroyedEntry> destroyed)
    {
        if (severedPart.ChildOrganIds.Count == 0)
            return;

        foreach (var organId in severedPart.ChildOrganIds)
        {
            for (int i = 0; i < allParts.Count; i++)
            {
                var organ = allParts[i];
                if (organ.ComponentId.Value != organId)
                    continue;

                // Destroy the organ
                organ.OrganHealth = 0f;

                var organDef = VitalOrganFatality.TryGetDefinition(speciesDefinition, organ.PartType);
                destroyed.Add(new OrganDestroyedEntry
                {
                    Organ = organ,
                    OrganType = organ.OrganType ?? organ.PartType.ToString(),
                    TriggersInstantDeath = organDef is { IsVital: true, DeathTimerSeconds: null },
                    DeathTimerSeconds = organDef?.DeathTimerSeconds
                });

                break;
            }
        }
    }

    /// <summary>
    /// Writes species <see cref="SpeciesDefinition.SeveranceBleedRates"/> onto the part so
    /// <see cref="BodyPartComponent.ActiveBleedRate"/> and ongoing <see cref="Physical.Body.BleedService"/> ticks
    /// use the same values. Returns the raw litres/sec stored (0 if none), for <see cref="SeveranceReport"/>.
    /// </summary>
    private static double CommitSeveranceBleedToPart(
        BodyPartComponent severedPart,
        SpeciesDefinition? speciesDefinition)
    {
        severedPart.AppliedSeveranceBleedLitresPerSec = 0.0;

        if (speciesDefinition?.SeveranceBleedRates is null)
            return 0.0;

        if (!speciesDefinition.SeveranceBleedRates.TryGetValue(severedPart.PartType, out var bleedRate))
            return 0.0;

        var rate = (double)bleedRate;
        severedPart.AppliedSeveranceBleedLitresPerSec = rate;
        return rate;
    }

    private static PlacedObject CreateSeveredLimbPlacedObject(
        BodyPartComponent severedPart,
        IReadOnlyList<BodyPartComponent> detachedParts,
        CreatureEntity target,
        SpeciesDefinition? speciesDefinition)
    {
        var depthLevel = target is MonsterInstance monster
            ? monster.DepthLevel
            : (int)MathF.Round(target.Z);
        var dungeonIndex = target is MonsterInstance m ? m.DungeonIndex : 0;
        var detachedMass = 0.0;
        for (var i = 0; i < detachedParts.Count; i++)
            detachedMass += detachedParts[i].Mass;

        return new PlacedObject
        {
            ObjectId = Guid.NewGuid(),
            Category = PlacedObjectCategory.BodyPart,
            Location = PlacedLocationContext.Dungeon,
            Position = new LocalPosition(target.X, target.Y, target.Z),
            DepthLevel = depthLevel,
            DungeonIndex = dungeonIndex,
            Mass = (float)(detachedMass > 0.0 ? detachedMass : severedPart.Mass),
            DisplayName = ResolveDetachedDisplayName(severedPart, detachedParts, speciesDefinition),
            IsActive = true,
            IsScrap = false,
            PartType = severedPart.PartType.ToString(),
            SpeciesId = new DefinitionId(target.SpeciesId)
        };
    }

    private static string ResolveDetachedDisplayName(
        BodyPartComponent severedPart,
        IReadOnlyList<BodyPartComponent> detachedParts,
        SpeciesDefinition? speciesDefinition)
    {
        if (speciesDefinition?.DetachedLimbGroups is not null && detachedParts.Count > 0)
        {
            var detachedTypes = detachedParts.Select(p => p.PartType).ToHashSet();
            for (var i = 0; i < speciesDefinition.DetachedLimbGroups.Count; i++)
            {
                var group = speciesDefinition.DetachedLimbGroups[i];
                if (group.RootPartType != severedPart.PartType)
                    continue;
                if (group.IncludedPartTypes.All(detachedTypes.Contains))
                    return $"Severed {group.DisplayName}";
            }
        }

        return $"Severed {severedPart.PartType}";
    }
}
