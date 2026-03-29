using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Models;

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
                Lifeforce = new LifeforceDto
                {
                    Current = c.LifeforceCurrent,
                    Max = c.LifeforceMax,
                    RegenPerSecond = c.LifeforceRegenPerSecond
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
                    ItemIds = c.Inventory.ItemIds.Select(id => id.Value.ToString("D")).ToList(),
                    Materials = c.MaterialBag.Select(ms => new MaterialStackDto
                    {
                        MaterialId = ms.MaterialId.Value,
                        MQ = ms.MQ,
                        Quantity = ms.Quantity,
                        Yield = ms.Yield
                    }).ToList()
                },
                Equipped = new EquipmentDto
                {
                    Slots = c.Equipment.Slots.ToDictionary(
                        k => k.Key.ToString(),
                        v => v.Value.Value.ToString("D"))
                }
            };
        }

        public static Character ToDomain(this CharacterDto dto)
        {
            var character = new Character
            {
                Id = new EntityId(Guid.Parse(dto.CharacterId)),
                Name = dto.Name ?? string.Empty,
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
                CurrentCarryMass = dto.CurrentCarryMass,
                MaxCarryMass = dto.MaxCarryMass
            };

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

            // Restore stats from DTO (replaces defaults)
            if (dto.Stats.TryGetValue("Strength", out var str)) character.Strength = str;
            if (dto.Stats.TryGetValue("Dexterity", out var dex)) character.Dexterity = dex;
            if (dto.Stats.TryGetValue("Intelligence", out var intel)) character.Intelligence = intel;
            if (dto.Stats.TryGetValue("CraftingSkill", out var cs)) character.CraftingSkill = cs;

            // Restore inventory item IDs
            if (dto.Inventory?.ItemIds != null)
            {
                foreach (var idStr in dto.Inventory.ItemIds)
                    character.Inventory.Add(new EntityId(Guid.Parse(idStr)));
            }

            // Restore material bag
            if (dto.Inventory?.Materials != null)
            {
                foreach (var ms in dto.Inventory.Materials)
                    character.AddMaterial(new MaterialStack(
                        new DefinitionId(ms.MaterialId),
                        ms.MQ, ms.Quantity, ms.Yield));
            }

            // Restore equipment slots
            if (dto.Equipped?.Slots != null)
            {
                foreach (var slot in dto.Equipped.Slots)
                {
                    if (Enum.TryParse<EquipmentSlot>(slot.Key, out var slotEnum))
                        character.Equipment.Equip(slotEnum, new EntityId(Guid.Parse(slot.Value)));
                }
            }

            return character;
        }
    }
}
