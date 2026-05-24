using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Layout;
using RandomDungeonFighter.CoreGameEngine.DungeonGen.Objectives;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Body;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping
{
    public static partial class DtoMapping
    {
        public static CharacterDto ToDto(this Character c)
        {
            return new CharacterDto
            {
                SchemaVersion = 1,
                DefinitionVersion = "1.0",
                CharacterId = c.Id.Value.ToString("D"),
                Name = c.Name,
                SpeciesId = c.SpeciesId ?? string.Empty,
                Race = (int)c.Race,
                Class = (int)c.Class,
                Kind = (int)c.Kind,
                BaseDamage = c.BaseDamage,
                IsDead = c.IsDead,
                Health = c.Health,
                MaxHealth = c.MaxHealth,
                HealthRegenPerSecond = c.HealthRegenPerSecond,
                BodyMaterialId = c.BodyMaterialId.Value,
                VisionRange = c.VisionRange,
                VisionArcDegrees = c.VisionArcDegrees,
                BodyParts = c.BodyParts.Select(bp => new BodyPartDto
                {
                    ComponentId = bp.ComponentId.Value,
                    MaterialId = bp.MaterialId.Value,
                    PartType = (int)bp.PartType,
                    WoundSeverity = (int)bp.CurrentWound,
                    ScratchCount = bp.ScratchCount,
                    CutCount = bp.CutCount,
                    DeepWoundCount = bp.DeepWoundCount,
                    BluntCutCount = bp.BluntCutCount,
                    BluntDeepWoundCount = bp.BluntDeepWoundCount,
                    IsSevered = bp.IsSevered,
                    AppliedSeveranceBleedLitresPerSec = bp.AppliedSeveranceBleedLitresPerSec,
                    BleedRateMultiplier = bp.BleedRateMultiplier,
                    Width = bp.Width,
                    Height = bp.Height,
                    Depth = bp.Depth,
                    JointType = (int)bp.JointType,
                    SpritePathTemplate = bp.SpritePathTemplate,
                    // Organ containment
                    ParentBodyPartId = bp.ParentBodyPartId?.ToString(),
                    ChildOrganIds = bp.ChildOrganIds.Count > 0
                        ? bp.ChildOrganIds.ConvertAll(g => g.ToString())
                        : null,
                    OrganHealth = bp.OrganHealth,
                    OrganType = bp.OrganType,
                    SideIndex = bp.SideIndex,
                    // Equipment
                    WornItems = bp.WornItems.Count > 0
                        ? bp.WornItems.ConvertAll(w => new WornItemEntryDto
                        {
                            ItemId = w.ItemId.Value.ToString(),
                            ItemPartId = w.ItemPartId.Value.ToString(),
                            LayerIndex = w.LayerIndex,
                            MaterialCategory = w.MaterialCategory,
                        })
                        : null,
                    HeldItemId = bp.HeldItemId?.Value.ToString(),
                    AimedStrikePenalty = bp.AimedStrikePenalty,
                }).ToList(),
                Blood = c.BodyParts.Count > 0 ? new BloodStateDto
                {
                    TotalVolume = c.Blood.TotalVolume,
                    CurrentVolume = c.Blood.CurrentVolume,
                    Type = (int)c.Blood.Type,
                    BloodColorPacked = c.Blood.BloodColorPacked
                } : null,
                Lifeforce = new LifeforceDto
                {
                    Current = c.LifeforceCurrent,
                    Max = c.LifeforceMax,
                    RegenPerSecond = c.LifeforceRegenPerSecond
                },
                Stamina = new StaminaDto
                {
                    Current = c.StaminaCurrent,
                    Max = c.StaminaMax,
                    RegenPerSecond = c.StaminaRegenPerSecond,
                    ExhaustionDebt = c.ExhaustionDebt
                },
                CurrentCarryMass = c.CurrentCarryMass,
                MaxCarryMass = c.MaxCarryMass,
                Stats = new Dictionary<string, double>
                {
                    ["Strength"] = c.Strength,
                    ["Dexterity"] = c.Dexterity,
                    ["Intelligence"] = c.Intelligence,
                    ["CraftingSkill"] = c.CraftingSkill
                },
                Inventory = new InventoryDto
                {
                    ItemIds = c.OwnedItemIds
                        .Where(id => !c.ResourceChunks.ContainsKey(id))
                        .Select(id => id.Value.ToString("D")).ToList(),
                    Materials = new List<MaterialStackDto>(),
                    ResourceChunks = c.ResourceChunks.Values.Select(rc => new ResourceChunkEntityDto
                    {
                        Id = rc.Id.Value.ToString("D"),
                        X = rc.X,
                        Y = rc.Y,
                        Z = rc.Z,
                        Width = rc.Width,
                        Height = rc.Height,
                        Depth = rc.Depth,
                        MaterialId = rc.MaterialId.Value,
                        Purity = rc.Purity,
                        Yield = rc.Yield
                    }).ToList(),
                    HeldBodyParts = c.HeldBodyParts.Select(h => new HeldBodyPartDto
                    {
                        ObjectId = h.ObjectId.Value.ToString("D"),
                        DisplayName = h.DisplayName,
                        PartType = (int)h.PartType,
                        SpeciesId = h.SpeciesId,
                        PrimaryMaterialId = h.PrimaryMaterialId.Value,
                        SurfaceHardness = h.SurfaceHardness,
                        PickupMassKg = h.PickupMassKg,
                        Width = h.Width,
                        Height = h.Height,
                        Depth = h.Depth,
                    }).ToList(),
                },
                HandSlots = c.BodyParts
                    .Where(bp => bp.PartType == BodyPartType.Hand)
                    .Select((bp, i) => new HandSlotDto
                    {
                        SlotIndex = i,
                        HeldItemId = bp.HeldItemId?.Value.ToString("D")
                    })
                    .Where(h => h.HeldItemId != null)
                    .ToArray(),
                DominantHandSideIndex = c.DominantHandSideIndex,
                CompletedDungeons = c.CompletedDungeons.Select(r => new DungeonCompletionRecordDto
                {
                    DungeonName = r.DungeonName,
                    CompletedAtUtc = r.CompletedAtUtc.ToString("o"),
                    Difficulty = r.Difficulty,
                    BossName = r.BossName,
                    BossStrength = r.BossStrength
                }).ToList()
            };
        }

        public static Character ToDomain(this CharacterDto dto, IDefinitionStore? definitionStore = null)
        {
            var character = new Character
            {
                Id = new EntityId(Guid.Parse(dto.CharacterId)),
                Name = dto.Name ?? string.Empty,
                SpeciesId = dto.SpeciesId ?? string.Empty,
                Race = (CharacterRace)dto.Race,
                Class = (CharacterClass)dto.Class,
                Kind = (CharacterKind)dto.Kind,
                BaseDamage = dto.BaseDamage,
                IsDead = dto.IsDead,
                Health = dto.Health,
                MaxHealth = dto.MaxHealth,
                HealthRegenPerSecond = dto.HealthRegenPerSecond,
                BodyMaterialId = new DefinitionId(dto.BodyMaterialId ?? "mat_flesh"),
                VisionRange = dto.VisionRange,
                VisionArcDegrees = dto.VisionArcDegrees,
                LifeforceCurrent = dto.Lifeforce.Current,
                LifeforceMax = dto.Lifeforce.Max,
                LifeforceRegenPerSecond = dto.Lifeforce.RegenPerSecond,
                StaminaCurrent = dto.Stamina.Max > 0 ? dto.Stamina.Current : 100.0,
                StaminaMax = dto.Stamina.Max > 0 ? dto.Stamina.Max : 100.0,
                StaminaRegenPerSecond = dto.Stamina.Max > 0 ? dto.Stamina.RegenPerSecond : 30.0,
                ExhaustionDebt = dto.Stamina.ExhaustionDebt,
                CurrentCarryMass = dto.CurrentCarryMass,
                MaxCarryMass = dto.MaxCarryMass
            };

            character.DominantHandSideIndex = dto.DominantHandSideIndex;

            // Migration guard: saved characters from before the health system
            // may have Health=0 and MaxHealth=0 — give them full health.
            // Skip if the character is explicitly marked dead.
            if (!character.IsDead)
            {
                if (character.MaxHealth <= 0f)
                    character.MaxHealth = 100f;
                if (character.Health <= 0f)
                    character.Health = character.MaxHealth;
            }

            // Restore body parts (wound/bleed system)
            if (dto.BodyParts is { Count: > 0 })
            {
                var parts = new List<BodyPartComponent>(dto.BodyParts.Count);
                foreach (var bp in dto.BodyParts)
                {
                    var part = new BodyPartComponent(
                        componentId: new EntityId(bp.ComponentId),
                        definitionId: new DefinitionId(((BodyPartType)bp.PartType).ToString()),
                        partType: (BodyPartType)bp.PartType,
                        width: bp.Width,
                        height: bp.Height,
                        depth: bp.Depth)
                    {
                        ScratchCount = bp.ScratchCount,
                        CutCount = bp.CutCount,
                        DeepWoundCount = bp.DeepWoundCount,
                        BluntCutCount = bp.BluntCutCount,
                        BluntDeepWoundCount = bp.BluntDeepWoundCount,
                        IsSevered = bp.IsSevered,
                        AppliedSeveranceBleedLitresPerSec = bp.AppliedSeveranceBleedLitresPerSec,
                        BleedRateMultiplier = bp.BleedRateMultiplier,
                        JointType = (JointType)bp.JointType,
                        SpritePathTemplate = bp.SpritePathTemplate,
                        // Organ containment
                        ParentBodyPartId = !string.IsNullOrEmpty(bp.ParentBodyPartId)
                            && Guid.TryParse(bp.ParentBodyPartId, out var parentGuid)
                            ? parentGuid : null,
                        ChildOrganIds = bp.ChildOrganIds is { Count: > 0 }
                            ? bp.ChildOrganIds.ConvertAll(s => Guid.TryParse(s, out var g) ? g : Guid.Empty)
                            : new List<Guid>(),
                        OrganHealth = bp.OrganHealth,
                        OrganType = bp.OrganType,
                        SideIndex = bp.SideIndex,
                        // Equipment
                        HeldItemId = !string.IsNullOrEmpty(bp.HeldItemId)
                            && Guid.TryParse(bp.HeldItemId, out var heldGuid)
                            ? new EntityId(heldGuid) : null,
                        AimedStrikePenalty = bp.AimedStrikePenalty,
                    };

                    // Legacy migration: populate from old WoundSeverity if new counts are empty
                    if (bp.ScratchCount == 0 && bp.CutCount == 0 && bp.DeepWoundCount == 0
                        && !bp.IsSevered && bp.WoundSeverity != 0)
                    {
                        part.CurrentWound = (WoundSeverity)bp.WoundSeverity;
                    }

                    part.MaterialId = new DefinitionId(bp.MaterialId ?? "mat_flesh");

                    // Restore worn items
                    if (bp.WornItems is { Count: > 0 })
                    {
                        foreach (var wDto in bp.WornItems)
                        {
                            if (Guid.TryParse(wDto.ItemId, out var wItemGuid)
                                && Guid.TryParse(wDto.ItemPartId, out var wPartGuid))
                            {
                                part.WornItems.Add(new WornItemEntry
                                {
                                    ItemId = new EntityId(wItemGuid),
                                    ItemPartId = new EntityId(wPartGuid),
                                    LayerIndex = wDto.LayerIndex,
                                    MaterialCategory = wDto.MaterialCategory,
                                });
                            }
                        }
                    }

                    parts.Add(part);
                }

                BodyPartSideIndexMigration.ApplyLegacyPairedPartFix(parts);

                character.SetBodyParts(parts);
                character.AttachBodyPartDensityResolvers(BodyPartDensityResolverFactory.Create(definitionStore));

                // Restore blood state (overrides the auto-calculated values from SetBodyParts)
                if (dto.Blood is not null)
                {
                    character.Blood = new BloodState
                    {
                        TotalVolume = dto.Blood.TotalVolume,
                        CurrentVolume = dto.Blood.CurrentVolume,
                        Type = (BloodType)dto.Blood.Type,
                        BloodColorPacked = dto.Blood.BloodColorPacked
                    };
                }
            }

            if (definitionStore is not null)
                character.ResolveSurfaceHardness(definitionStore);

            // Restore stats from DTO (replaces defaults)
            if (dto.Stats.TryGetValue("Strength", out var str)) character.Strength = str;
            if (dto.Stats.TryGetValue("Dexterity", out var dex)) character.Dexterity = dex;
            if (dto.Stats.TryGetValue("Intelligence", out var intel)) character.Intelligence = intel;
            if (dto.Stats.TryGetValue("CraftingSkill", out var cs)) character.CraftingSkill = cs;

            // Restore inventory item IDs
            if (dto.Inventory?.ItemIds != null)
            {
                foreach (var idStr in dto.Inventory.ItemIds)
                    character.AddOwnedItem(new EntityId(Guid.Parse(idStr)));
            }

            // Migrate legacy material bag entries to resource chunks
            if (dto.Inventory?.Materials != null)
            {
                foreach (var ms in dto.Inventory.Materials)
                {
                    if (ms.Quantity <= 0) continue;
                    var chunk = ResourceChunkService.CreateFromMass(
                        new DefinitionId(ms.MaterialId),
                        ms.Quantity,
                        density: 1.0,
                        purity: ms.MQ / 100.0,
                        yield: ms.Yield / 100.0);
                    character.AddResourceChunk(chunk);
                }
            }

            // Restore resource chunks
            if (dto.Inventory?.ResourceChunks != null)
            {
                foreach (var rc in dto.Inventory.ResourceChunks)
                {
                    var chunk = new ResourceChunkEntity
                    {
                        Id = new EntityId(Guid.Parse(rc.Id)),
                        X = rc.X,
                        Y = rc.Y,
                        Z = rc.Z,
                        MaterialId = new DefinitionId(rc.MaterialId),
                        Purity = rc.Purity,
                        Yield = rc.Yield
                    };
                    chunk.Width = (float)rc.Width;
                    chunk.Height = (float)rc.Height;
                    chunk.Depth = (float)rc.Depth;
                    character.AddResourceChunk(chunk);
                }
            }

            if (dto.Inventory?.HeldBodyParts is { Count: > 0 })
            {
                foreach (var h in dto.Inventory.HeldBodyParts)
                {
                    if (!Guid.TryParse(h.ObjectId, out var partId))
                        partId = Guid.NewGuid();

                    character.AddHeldBodyPart(new HeldBodyPart
                    {
                        ObjectId = new EntityId(partId),
                        DisplayName = h.DisplayName ?? string.Empty,
                        PartType = (BodyPartType)h.PartType,
                        SpeciesId = h.SpeciesId ?? string.Empty,
                        PrimaryMaterialId = new DefinitionId(
                            string.IsNullOrWhiteSpace(h.PrimaryMaterialId) ? "mat_flesh" : h.PrimaryMaterialId),
                        SurfaceHardness = h.SurfaceHardness,
                        PickupMassKg = h.PickupMassKg,
                        Width = h.Width,
                        Height = h.Height,
                        Depth = h.Depth,
                    });
                }
            }

            if (definitionStore is not null)
            {
                var densityResolver = BodyPartDensityResolverFactory.Create(definitionStore);
                character.AttachResourceChunkDensityResolvers(densityResolver);
            }

            // Restore held items from HandSlots (body-part model)
            if (dto.HandSlots is { Length: > 0 })
            {
                foreach (var hs in dto.HandSlots)
                {
                    if (hs.HeldItemId is null) continue;
                    character.TryHoldItem(new EntityId(Guid.Parse(hs.HeldItemId)));
                }
            }
            else if (dto.Equipped?.Slots != null)
            {
                // Legacy migration: restore from old EquipmentDto MainHand slot
                foreach (var slot in dto.Equipped.Slots)
                {
                    if (slot.Key == "MainHand")
                        character.TryHoldItem(new EntityId(Guid.Parse(slot.Value)));
                }
            }

            // Restore dungeon completion records
            if (dto.CompletedDungeons is { Count: > 0 })
            {
                foreach (var rec in dto.CompletedDungeons)
                {
                    character.CompletedDungeons.Add(new DungeonCompletionRecord
                    {
                        DungeonName = rec.DungeonName ?? "",
                        CompletedAtUtc = DateTime.TryParse(rec.CompletedAtUtc, null,
                            System.Globalization.DateTimeStyles.RoundtripKind, out var dt)
                            ? dt : DateTime.UtcNow,
                        Difficulty = rec.Difficulty,
                        BossName = rec.BossName ?? "",
                        BossStrength = rec.BossStrength
                    });
                }
            }

            return character;
        }
    }
}
