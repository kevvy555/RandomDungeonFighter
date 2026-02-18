using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Events;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Crafting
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
