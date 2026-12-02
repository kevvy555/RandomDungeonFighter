using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items;

/// <summary>Reusable assembly geometry. Existing item parts carry assembly-space
/// transforms, with X right, Y down, and Z depth. Equipped geometry converts at the physical boundary; all consumers share this contract.</summary>
public readonly record struct PhysicalItemGeometry(EntityId PartId, Vector3 Center, Vector3 Size, float RotationRadians)
{
    public Quaternion Orientation { get; init; } = Quaternion.Identity;

    // Equipment uses the same conversion as Core mass and physical geometry.
    public const float EquippedAssemblyScale = PhysicalItemMeasurements.CatalogueMetresPerUnit;

    public static PhysicalItemGeometry FromPart(ItemPartComponent part, Transform3D? origin = null, float assemblyScale = 1f)
    {
        if (!float.IsFinite(assemblyScale) || assemblyScale <= 0)
            throw new ArgumentOutOfRangeException(nameof(assemblyScale));
        var t = part.Transform;
        var o = origin ?? Transform3D.Identity;
        var q=t.Orientation();
        return new PhysicalItemGeometry(part.PartId,
            new Vector3(Finite((t.X - o.X) * assemblyScale), -Finite((t.Y - o.Y) * assemblyScale), Finite((t.Z - o.Z) * assemblyScale)),
            new Vector3(Dimension(part.Width, t.ScaleX * assemblyScale), Dimension(part.Height, t.ScaleY * assemblyScale), Dimension(part.Depth, t.ScaleZ * assemblyScale)),
            -Finite(t.RotationDeg) * MathF.PI / 180f)
        {
            Orientation=new Quaternion(-q.X,q.Y,-q.Z,q.W)
        };
    }

    public static IReadOnlyList<PhysicalItemGeometry> ForHeldItem(ItemInstance item, float assemblyScale = 1f)
    {
        if (!item.Parts.TryGetValue(item.RootPartId, out var root))
            return Array.Empty<PhysicalItemGeometry>();
        return item.Parts.Values.Where(p => p.Durability.Current01 > 0)
            .Select(p => FromPart(p, root.Transform, assemblyScale)).ToArray();
    }

    private static float Dimension(double value, double scale)
    {
        var dimension = Math.Abs(value * scale);
        return double.IsFinite(dimension) ? (float)Math.Clamp(dimension, .001, 100) : .001f;
    }

    private static float Finite(double value) => double.IsFinite(value) ? (float)Math.Clamp(value, -100000, 100000) : 0;
}
