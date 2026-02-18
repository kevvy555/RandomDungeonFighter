using System.Collections.Generic;
using RandomDungeonFighter.Core.Items.Derived;
using RandomDungeonFighter.Core.Items.Events;
using RandomDungeonFighter.Core.Items.Instances;
using RandomDungeonFighter.Core.Items.Validation;

namespace RandomDungeonFighter.Core.Items.Crafting.Facade
{
    public sealed record TryAttachResult(
        ItemInstance Item,
        ValidationResult Validation,
        ItemDerivedStats? DerivedStatsPreview,
        IReadOnlyList<IGameEvent> Events);
}
