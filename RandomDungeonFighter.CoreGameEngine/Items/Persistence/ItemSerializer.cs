using System;
using System.Text.Json;
using System.Text.Json.Serialization;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Snapshots;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence
{
    public sealed class ItemSerializer : IItemSerializer
    {
        private readonly IDefinitionStore? _definitionStore;

        public ItemSerializer(IDefinitionStore? definitionStore = null)
        {
            _definitionStore = definitionStore;
        }

        private static readonly JsonSerializerOptions Options = new()
        {
            WriteIndented = true,
            AllowTrailingCommas = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        public ItemDto ToDto(ItemInstance item) => item.ToDto();

        public ItemInstance FromDto(ItemDto dto) => dto.ToDomain(_definitionStore);

        public StatusEffectInstanceDto ToDto(StatusEffectInstance status)
        {
            return new StatusEffectInstanceDto(
                StatusId: status.StatusId.Value,
                SourceItemId: status.SourceItemId.Value.ToString(),
                TargetId: status.TargetId.Value.ToString(),
                Stacks: status.Stacks,
                RemainingSeconds: status.RemainingSeconds);
        }

        public StatusEffectInstance FromDto(StatusEffectInstanceDto dto)
        {
            return new StatusEffectInstance(
                StatusId: new DefinitionId(dto.StatusId),
                SourceItemId: new EntityId(Guid.Parse(dto.SourceItemId)),
                TargetId: new EntityId(Guid.Parse(dto.TargetId)),
                Stacks: dto.Stacks,
                RemainingSeconds: dto.RemainingSeconds);
        }

        public CharacterSnapshotDto ToDto(ICreatureStats character)
        {
            return new CharacterSnapshotDto(
                CharacterId: character.CharacterId.Value.ToString(),
                LifeforceCurrent: character.LifeforceCurrent,
                LifeforceMax: character.LifeforceMax,
                LifeforceRegenPerSecond: character.LifeforceRegenPerSecond,
                CurrentCarryMass: character.CurrentCarryMass,
                MaxCarryMass: character.MaxCarryMass,
                Strength: character.Strength,
                Dexterity: character.Dexterity,
                Intelligence: character.Intelligence,
                CraftingSkill: character.CraftingSkill);
        }

        public ICreatureStats FromDto(CharacterSnapshotDto dto)
        {
            var c = new MinimalCreatureStats(new EntityId(Guid.Parse(dto.CharacterId)))
            {
                LifeforceCurrent = dto.LifeforceCurrent,
                LifeforceMax = dto.LifeforceMax,
                LifeforceRegenPerSecond = dto.LifeforceRegenPerSecond,
                CurrentCarryMass = dto.CurrentCarryMass,
                MaxCarryMass = dto.MaxCarryMass,
                Strength = dto.Strength,
                Dexterity = dto.Dexterity,
                Intelligence = dto.Intelligence,
                CraftingSkill = dto.CraftingSkill
            };

            return c;
        }

        public string ToJson<T>(T dto, bool indented = true)
        {
            var opts = new JsonSerializerOptions(Options) { WriteIndented = indented };
            return JsonSerializer.Serialize(dto, opts);
        }

        public T FromJson<T>(string json)
        {
            var obj = JsonSerializer.Deserialize<T>(json, Options);
            if (obj is null) throw new InvalidOperationException("Failed to deserialize JSON.");
            return obj;
        }
    }
}
