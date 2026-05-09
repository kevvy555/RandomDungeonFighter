using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Snapshots;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence
{
    public interface IItemSerializer
    {
        ItemDto ToDto(ItemInstance item);
        ItemInstance FromDto(ItemDto dto);

        StatusEffectInstanceDto ToDto(StatusEffectInstance status);
        StatusEffectInstance FromDto(StatusEffectInstanceDto dto);

        CharacterSnapshotDto ToDto(ICreatureStats character);
        ICreatureStats FromDto(CharacterSnapshotDto dto);

        string ToJson<T>(T dto, bool indented = true);
        T FromJson<T>(string json);
    }
}
