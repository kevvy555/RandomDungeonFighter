using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Items;

/// <summary>Presentation adapter for Core's authoritative assembly geometry.</summary>
public readonly record struct ItemPrimitiveGeometry(EntityId PartId,Vector3 Center,Vector3 Size,float RotationRadians)
{
    public Quaternion Orientation {get;init;}=Quaternion.Identity;
    public const float EquippedAssemblyScale=PhysicalItemGeometry.EquippedAssemblyScale;

    private static ItemPrimitiveGeometry Project(PhysicalItemGeometry geometry)
        =>new(geometry.PartId,geometry.Center,geometry.Size,geometry.RotationRadians){Orientation=geometry.Orientation};

    public static ItemPrimitiveGeometry FromPart(ItemPartComponent part,Transform3D? origin=null,float assemblyScale=1f)
        =>Project(PhysicalItemGeometry.FromPart(part,origin,assemblyScale));

    public static IReadOnlyList<ItemPrimitiveGeometry> ForHeldItem(ItemInstance item,float assemblyScale=1f)
        =>PhysicalItemGeometry.ForHeldItem(item,assemblyScale).Select(Project).ToArray();
}
