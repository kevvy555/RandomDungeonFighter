using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    public sealed record ProcessMaterialsResult(
        IReadOnlyList<MaterialStack> Outputs,
        IReadOnlyList<IGameEvent> Events);

    public sealed record CraftPartResult(
        PartInstance Part,
        IReadOnlyList<IGameEvent> Events);

    public sealed record CreateEmptyItemResult(
        ItemInstance Item,
        IReadOnlyList<IGameEvent> Events);

    public sealed record AssemblyResult(
        ItemInstance Item,
        ValidationResult Validation,
        IReadOnlyList<IGameEvent> Events);

    public sealed record DetachResult(
        ItemInstance Item,
        IReadOnlyList<EntityId> DetachedRootPartIds,
        IReadOnlyList<EntityId> RemovedPartIds,
        IReadOnlyList<IGameEvent> Events);
}
