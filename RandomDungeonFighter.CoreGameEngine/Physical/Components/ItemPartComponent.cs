using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Physical.Components;

/// <summary>
/// A physical component used in the crafting/items system — the successor to <c>PartInstance</c>.
/// Extends <see cref="ComponentObject"/> with crafting-domain properties: material quality and assembly quality.
/// Dimensions (Width/Height/Depth) drive mass via <see cref="PhysicalBase"/>.
/// </summary>
public sealed class ItemPartComponent : ComponentObject
{
    /// <summary>
    /// Alias for <see cref="ComponentObject.ComponentId"/>.
    /// Kept for backward compatibility with all existing consumers of <c>PartInstance.PartId</c>.
    /// </summary>
    public EntityId PartId => ComponentId;

    /// <summary>Material Quality 0–100. Higher = denser, stronger, more durable material.</summary>
    public int MQ { get; set; }

    /// <summary>Assembly Quality 0–100. Higher = better crafted, more precise, better handling.</summary>
    public int AQ { get; set; }

    /// <summary>
    /// 2D projection of <see cref="ComponentObject.Transform"/> for rendering and existing 2D calculations.
    /// Setting this value updates the underlying <see cref="ComponentObject.Transform"/> (Z and ScaleZ preserved).
    /// </summary>
    public Transform2D Transform2D
    {
        get => Transform.To2D();
        set => Transform = Transform with { X=value.X,Y=value.Y,RotationDeg=value.RotationDeg,ScaleX=value.ScaleX,ScaleY=value.ScaleY };
    }

    /// <summary>
    /// Optional compartment provided by this part for container-capable items.
    /// <see langword="null"/> when this part does not contribute storage volume.
    /// </summary>
    public Compartment? Compartment { get; set; }

    public ItemPartComponent(
        EntityId componentId,
        DefinitionId definitionId,
        DefinitionId materialId,
        int mq,
        int aq,
        Transform3D transform,
        DurabilityState durability,
        InstabilityState instability,
        double width,
        double height,
        double depth,
        Func<DefinitionId, double>? densityResolver = null)
        : base(componentId, definitionId)
    {
        MaterialId = materialId;
        MQ = mq;
        AQ = aq;
        Transform = transform;
        Durability = durability;
        Instability = instability;
        Width = width;
        Height = height;
        Depth = depth;
        DensityResolver = densityResolver;
    }
}
