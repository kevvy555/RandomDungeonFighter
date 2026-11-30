using Godot;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Items;

/// <summary>One reusable primitive per actual crafted part. No asset or gameplay dependency.</summary>
public sealed class PrimitiveItemMesh
{
    private readonly StandardMaterial3D _material = new();
    public MeshInstance3D Node { get; } = new() { Mesh = new BoxMesh { Size = Vector3.One } };

    public PrimitiveItemMesh() => Node.MaterialOverride = _material;

    public void Update(ItemPartComponent part, ItemPrimitiveGeometry geometry, TerrainMaterialPalette palette)
    {
        Node.Position = new Vector3(geometry.Center.X, geometry.Center.Y, geometry.Center.Z);
        var q=geometry.Orientation;
        Node.Quaternion=new Quaternion(q.X,q.Y,q.Z,q.W);
        Node.Scale = new Vector3(geometry.Size.X, geometry.Size.Y, geometry.Size.Z);
        var condition = double.IsFinite(part.Durability.Current01)
            ? (float)Math.Clamp(part.Durability.Current01, 0, 1) : 0f;
        _material.AlbedoColor = palette.GetColor(part.MaterialId).Darkened((1-condition)*.5f);
    }
}
