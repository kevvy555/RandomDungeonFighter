using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence
{
    public sealed record SessionState(
        SchemaVersion SchemaVersion,
        DefinitionVersion DefinitionVersion,
        EntityId SessionId,
        IReadOnlyList<EntityId> CharacterIds,
        IReadOnlyList<EntityId> ItemIds,
        long Tick);
}
