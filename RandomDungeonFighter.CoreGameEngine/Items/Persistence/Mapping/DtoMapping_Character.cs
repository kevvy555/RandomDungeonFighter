using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping
{
    public static partial class DtoMapping
    {
        public static CharacterDto ToDto(this CharacterInstanceState c)
        {
            return new CharacterDto
            {
                SchemaVersion = c.SchemaVersion.Value,
                DefinitionVersion = c.DefinitionVersion.Value,
                CharacterId = c.CharacterId.Value.ToString("D"),
                Attributes = new AttributesDto
                {
                    Strength = c.Attributes.Strength,
                    MagicalAttribute = c.Attributes.MagicalAttribute
                },
                Crafting = new CraftingDto
                {
                    Skills = c.Crafting.Skills.ToDictionary(k => k.Key.Value, v => v.Value),
                    Aptitudes = new AptitudesDto
                    {
                        Physical = c.Crafting.Aptitudes.Physical,
                        Precision = c.Crafting.Aptitudes.Precision,
                        Arcane = c.Crafting.Aptitudes.Arcane
                    }
                },
                Lifeforce = new LifeforceDto
                {
                    Current = c.Lifeforce.Current,
                    Max = c.Lifeforce.Max,
                    IsExhausted = c.Lifeforce.IsExhausted,
                    ExhaustionCooldownSecondsRemaining = c.Lifeforce.ExhaustionCooldownSecondsRemaining
                },
                Stamina = new StaminaDto
                {
                    Current = c.Stamina.Current,
                    Max = c.Stamina.Max
                },
                Inventory = new InventoryDto
                {
                    ItemIds = c.Inventory.ItemIds.Select(id => id.Value.ToString("D")).ToList(),
                    Materials = c.Inventory.Materials.Select(m => new MaterialStackDto
                    {
                        MaterialId = m.MaterialId.Value,
                        MQ = m.MQ,
                        Quantity = m.Quantity
                    }).ToList()
                },
                Equipped = new EquipmentDto
                {
                    MainHandItemId = c.Equipped.MainHandItemId?.Value.ToString("D"),
                    OffHandItemId = c.Equipped.OffHandItemId?.Value.ToString("D"),
                    ArmorItemIds = c.Equipped.ArmorItemIds.Select(id => id.Value.ToString("D")).ToList()
                }
            };
        }

        public static CharacterInstanceState ToDomain(this CharacterDto dto)
        {
            var schema = new SchemaVersion(dto.SchemaVersion);
            var defVer = new DefinitionVersion(dto.DefinitionVersion);
            var id = new EntityId(Guid.Parse(dto.CharacterId));

            var skills = (dto.Crafting?.Skills ?? new Dictionary<string, double>())
                .ToDictionary(k => new DefinitionId(k.Key), v => v.Value);

            var apt = dto.Crafting?.Aptitudes ?? new AptitudesDto();

            return new CharacterInstanceState(
                schema,
                defVer,
                id,
                new CharacterAttributes(dto.Attributes.Strength, dto.Attributes.MagicalAttribute),
                new CraftingProfile(skills, new CraftingAptitudes(apt.Physical, apt.Precision, apt.Arcane)),
                new LifeforceState(dto.Lifeforce.Current, dto.Lifeforce.Max, dto.Lifeforce.IsExhausted, dto.Lifeforce.ExhaustionCooldownSecondsRemaining),
                new StaminaState(dto.Stamina.Current, dto.Stamina.Max),
                new InventoryState(
                    dto.Inventory.ItemIds.Select(id => new EntityId(Guid.Parse(id))).ToList(),
                    dto.Inventory.Materials.Select(m => new MaterialStack(new DefinitionId(m.MaterialId), m.MQ, m.Quantity)).ToList()),
                new EquipmentState(
                    dto.Equipped.MainHandItemId != null ? new EntityId(Guid.Parse(dto.Equipped.MainHandItemId)) : null,
                    dto.Equipped.OffHandItemId != null ? new EntityId(Guid.Parse(dto.Equipped.OffHandItemId)) : null,
                    dto.Equipped.ArmorItemIds.Select(id => new EntityId(Guid.Parse(id))).ToList()));
        }
    }
}
