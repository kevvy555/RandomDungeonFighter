using RandomDungeonFighter.CoreGameEngine.Animation;
using Godot;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.Godot.GraphicsEngine.Items;
using RandomDungeonFighter.Godot.GraphicsEngine.World;
using NumericsVector = System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Equipment follows the recorded hand and worn-part component IDs.
/// Rendering never reassigns equipment or changes grip ownership.</summary>
public sealed class CreatureEquipmentVisuals(TerrainMaterialPalette palette, Func<EntityId, ItemInstance?> resolveItem)
{
    private readonly record struct Key(EntityId BodyId, EntityId ItemId, EntityId PartId, int Layer);
    private readonly Dictionary<Key, PrimitiveItemMesh> _meshes = new();

    public void Refresh(IEnumerable<(RigPart Layout, Node3D Node)> joints)
    {
        var active = new HashSet<Key>();
        foreach (var (layout, joint) in joints)
        {
            if (!joint.Visible) continue;
            var part = layout.Part;
            if (part.HeldItemId is { } held && resolveItem(held) is { } item)
                ShowHeld(layout, joint, item, active);
            foreach (var worn in part.WornItems)
            {
                if (resolveItem(worn.ItemId) is not { } clothing ||
                    !clothing.Parts.TryGetValue(worn.ItemPartId, out var component) ||
                    component.Durability.Current01 <= 0) continue;
                var geometry = ItemPrimitiveGeometry.FromPart(component, component.Transform);
                // The recorded worn component is positioned at its body part;
                // layer separation is visual only, not an armour coverage rule.
                var offset = layout.MeshCenter + new NumericsVector(0, 0,
                    (layout.Size.Z + geometry.Size.Z) / 2 + Math.Max(0,worn.LayerIndex) * .002f);
                var key = new Key(part.ComponentId, clothing.ItemId, component.PartId, worn.LayerIndex);
                Show(key, joint, component, geometry with { Center = offset }, active);
            }
        }
        foreach (var key in _meshes.Keys.Where(key => !active.Contains(key)).ToArray())
        {
            var mesh = _meshes[key].Node;
            mesh.GetParent()?.RemoveChild(mesh);
            mesh.QueueFree();
            _meshes.Remove(key);
        }
    }

    private void ShowHeld(RigPart layout, Node3D joint, ItemInstance item, HashSet<Key> active)
    {
        foreach (var geometry in ItemPrimitiveGeometry.ForHeldItem(item))
        {
            var key = new Key(layout.Part.ComponentId, item.ItemId, geometry.PartId, -1);
            // The root component is the hand-local grip origin. Additional
            // assembled parts retain all three saved translation axes.
            var origin = layout.MeshCenter + new NumericsVector(0, 0, layout.Size.Z * .6f);
            Show(key, joint, item.Parts[geometry.PartId], geometry with { Center = geometry.Center + origin }, active);
        }
    }

    private void Show(Key key, Node3D joint, ItemPartComponent part, ItemPrimitiveGeometry geometry, HashSet<Key> active)
    {
        if (!active.Add(key)) return;
        if (!_meshes.TryGetValue(key, out var mesh))
        {
            mesh = new PrimitiveItemMesh();
            joint.AddChild(mesh.Node);
            _meshes.Add(key, mesh);
        }
        mesh.Update(part, geometry, palette);
    }
}
