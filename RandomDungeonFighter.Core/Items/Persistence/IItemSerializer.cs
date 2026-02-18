using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Persistence.Dto;

namespace RandomDungeonFighter.Core.Items.Persistence
{
    public interface IItemSerializer
    {
        ItemInstanceDto ToDto(ItemInstance item);
        ItemInstance FromDto(ItemInstanceDto dto);

        StatusEffectInstanceDto ToDto(StatusEffectInstance status);
        StatusEffectInstance FromDto(StatusEffectInstanceDto dto);

        CharacterSnapshotDto ToDto(CharacterInstance character);
        CharacterInstance FromDto(CharacterSnapshotDto dto);

        string ToJson<T>(T dto, bool indented = true);
        T FromJson<T>(string json);
    }
}
