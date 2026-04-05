using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting
{
    /// <summary>
    /// Result of chunk-based material processing. Outputs are EntityIds of
    /// <see cref="WorldObjects.ResourceChunkEntity"/> objects created by processing.
    /// </summary>
    public sealed record ProcessChunksResult(
        IReadOnlyList<EntityId> OutputChunkIds,
        IReadOnlyList<IGameEvent> Events);

    public sealed record CraftPartResult(
        ItemPartComponent Part,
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
