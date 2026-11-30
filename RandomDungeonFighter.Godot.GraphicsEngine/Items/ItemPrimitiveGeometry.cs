using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Items;

/// <summary>Reusable assembly geometry in metres. Existing item parts carry assembly-space
/// transforms, with X right, Y down, and Z depth. Convert once at the rendering boundary.</summary>
public readonly record struct ItemPrimitiveGeometry(EntityId PartId, Vector3 Center, Vector3 Size, float RotationRadians)
{
    public Quaternion Orientation { get; init; } = Quaternion.Identity;

    public static ItemPrimitiveGeometry FromPart(ItemPartComponent part, Transform3D? origin = null)
    {
        var t = part.Transform;
        var o = origin ?? Transform3D.Identity;
        var q=t.Orientation();
        return new ItemPrimitiveGeometry(part.PartId,
            new Vector3(Finite(t.X - o.X), -Finite(t.Y - o.Y), Finite(t.Z - o.Z)),
            new Vector3(Dimension(part.Width, t.ScaleX), Dimension(part.Height, t.ScaleY), Dimension(part.Depth, t.ScaleZ)),
            -Finite(t.RotationDeg) * MathF.PI / 180f)
        {
            Orientation=new Quaternion(-q.X,q.Y,-q.Z,q.W)
        };
    }

    public static IReadOnlyList<ItemPrimitiveGeometry> ForHeldItem(ItemInstance item)
    {
        if (!item.Parts.TryGetValue(item.RootPartId, out var root))
            return Array.Empty<ItemPrimitiveGeometry>();
        return item.Parts.Values.Where(p => p.Durability.Current01 > 0)
            .Select(p => FromPart(p, root.Transform)).ToArray();
    }

    private static float Dimension(double value, double scale)
    {
        var dimension = Math.Abs(value * scale);
        return double.IsFinite(dimension) ? (float)Math.Clamp(dimension, .001, 100) : .001f;
    }

    private static float Finite(double value) => double.IsFinite(value) ? (float)Math.Clamp(value, -100000, 100000) : 0;
}
