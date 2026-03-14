using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;

namespace RandomDungeonFighter.CoreGameEngine.Services;

/// <summary>
/// Converts a successful <see cref="MineVoxelResult"/> into a raw
/// <see cref="MaterialInstance"/> that can be added to a player's inventory
/// or fed into the processing pipeline.
/// </summary>
public sealed class MiningYieldService
{
    private readonly IDefinitionStore _defs;

    /// <summary>Quantity of material yielded per mined voxel.</summary>
    private const double YieldPerVoxel = 1.0;

    /// <summary>Purity of raw-mined material (before any processing).</summary>
    private const double RawPurity = 0.7;

    public MiningYieldService(IDefinitionStore defs)
    {
        _defs = defs;
    }

    /// <summary>
    /// Creates a raw <see cref="MaterialInstance"/> from a successful mining result.
    /// Returns <c>null</c> if the result was unsuccessful or the material ID is unknown.
    /// </summary>
    public MaterialInstance? CreateYield(MineVoxelResult result)
    {
        if (!result.Success)
            return null;

        if (result.MaterialId == default)
            return null;

        if (!_defs.TryGetMaterial(result.MaterialId, out _))
            return null;

        return MaterialInstanceAdapter.CreateRawInstance(
            result.MaterialId,
            YieldPerVoxel,
            _defs,
            purity: RawPurity);
    }
}
