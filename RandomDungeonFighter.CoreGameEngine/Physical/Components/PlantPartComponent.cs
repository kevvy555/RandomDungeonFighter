using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// A physical component of a plant or flora entity.
/// Stub implementation — growth/moisture properties reserved for future biome systems.
/// </summary>
public sealed class PlantPartComponent : ComponentObject
{
    /// <summary>Current growth stage (0 = seed, higher = more mature).</summary>
    public int GrowthStage { get; set; }

    /// <summary>Current moisture level (0.0 = dry, 1.0 = saturated).</summary>
    public double MoistureLevel { get; set; }

    public PlantPartComponent(
        EntityId componentId,
        DefinitionId definitionId,
        double width,
        double height,
        double depth,
        Func<DefinitionId, double>? densityResolver = null)
        : base(componentId, definitionId)
    {
        Width = width;
        Height = height;
        Depth = depth;
        DensityResolver = densityResolver;
    }
}
