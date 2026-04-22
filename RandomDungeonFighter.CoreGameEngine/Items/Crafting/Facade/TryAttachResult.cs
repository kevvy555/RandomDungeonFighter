using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Events;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting.Facade
{
    public sealed record TryAttachResult(
        ItemInstance Item,
        ValidationResult Validation,
        ItemDerivedStats? DerivedStatsPreview,
        IReadOnlyList<IGameEvent> Events);
}
