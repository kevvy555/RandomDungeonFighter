using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;

namespace RandomDungeonFighter.Core.Items.Persistence
{
    public sealed record SessionState(
        SchemaVersion SchemaVersion,
        DefinitionVersion DefinitionVersion,
        EntityId SessionId,
        IReadOnlyList<EntityId> CharacterIds,
        IReadOnlyList<EntityId> ItemIds,
        long Tick);
}
