using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Items.Generation;

/// <summary>
/// Returns a fixed single <see cref="ItemGenerationRequest"/> regardless of RNG or defs.
/// </summary>
public sealed class FixedSingleRequestProfile : IItemGenerationProfile
{
    private readonly IReadOnlyList<ItemGenerationRequest> _requests;

    public FixedSingleRequestProfile(ItemGenerationRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        _requests = [request];
    }

    public IReadOnlyList<ItemGenerationRequest> CreateRequests(Random rng, IDefinitionStore defs) => _requests;
}