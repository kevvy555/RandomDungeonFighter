using System;
using System.Linq;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Persistence.Dto;

namespace RandomDungeonFighter.Core.Items.Persistence.Mapping
{
    public static partial class DtoMapping
    {
        public static SessionDto ToDto(this Items.Persistence.SessionState s)
        {
            return new SessionDto
            {
                SchemaVersion = s.SchemaVersion.Value,
                DefinitionVersion = s.DefinitionVersion.Value,
                SessionId = s.SessionId.Value.ToString("D"),
                Tick = s.Tick,
                CharacterIds = s.CharacterIds.Select(x => x.Value.ToString("D")).ToList(),
                ItemIds = s.ItemIds.Select(x => x.Value.ToString("D")).ToList()
            };
        }

        public static Items.Persistence.SessionState ToDomain(this SessionDto dto)
        {
            return new Items.Persistence.SessionState(
                new SchemaVersion(dto.SchemaVersion),
                new DefinitionVersion(dto.DefinitionVersion),
                new EntityId(Guid.Parse(dto.SessionId)),
                dto.CharacterIds.Select(s => new EntityId(Guid.Parse(s))).ToList(),
                dto.ItemIds.Select(s => new EntityId(Guid.Parse(s))).ToList(),
                dto.Tick
            );
        }
    }
}
