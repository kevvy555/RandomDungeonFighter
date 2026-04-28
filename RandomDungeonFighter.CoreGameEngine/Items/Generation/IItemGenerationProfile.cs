using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Generation;

/// <summary>
/// Strategy that produces <see cref="ItemGenerationRequest"/> entries describing
/// what items to generate. Profiles are creature-agnostic — they only decide
/// *what* to build, never *where* to equip.
/// </summary>
public interface IItemGenerationProfile
{
    /// <summary>
    /// Creates zero or more item generation requests using the provided RNG
    /// and definition store.
    /// </summary>
    IReadOnlyList<ItemGenerationRequest> CreateRequests(Random rng, IDefinitionStore defs);
}
