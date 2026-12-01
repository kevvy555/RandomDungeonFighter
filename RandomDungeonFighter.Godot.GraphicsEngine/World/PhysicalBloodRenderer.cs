using Godot;
using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Creatures;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Derived, bounded floor-deposit meshes. Canonical body state owns all deposits.</summary>
internal sealed class PhysicalBloodRenderer(Node3D parent)
{
    private readonly Dictionary<(VoxelAddress Cell, uint Colour), MeshInstance3D> _meshes = new();
    private readonly CylinderMesh _mesh = new() { TopRadius = .5f, BottomRadius = .5f, Height = 1, RadialSegments = 12 };
    private CelestialBodyState? _body;

    public void Refresh(CelestialBodyState? body, SpatialCoordinate player, RenderCoordinateMapper mapper,
        WorldVolumeQueries world, ComponentRenderMode mode, bool showFloor,(long Segment,int Local)? upperLayer=null)
    {
        if (!ReferenceEquals(_body, body)) { Clear(); _body = body; }
        var visible = new HashSet<(VoxelAddress Cell, uint Colour)>();
        if (body is not null && showFloor && mode != ComponentRenderMode.Invisible)
        {
            foreach (var mark in body.BloodMarks.Near(player, mapper.SegmentSize, 24)
                .Where(m=>WorldCutaway.Includes(m.Cell,upperLayer))
                .OrderBy(m => DistanceSquared(m.Cell.Center, player, mapper.SegmentSize)).Take(512))
            {
                if (world.GetKind(mark.Cell) != SegmentTileKind.Open ||
                    !world.IsSolid(mark.Cell.Offset(0, 0, -1, mapper.SegmentSize))) continue;
                var key = (mark.Cell, mark.Colour);
                visible.Add(key);
                if (!_meshes.TryGetValue(key, out var mesh))
                {
                    mesh = new MeshInstance3D
                    {
                        Mesh = _mesh,
                        MaterialOverride = new StandardMaterial3D
                        {
                            AlbedoColor = CorpseBloodVisuals.BloodColor(mark.Colour).Darkened(.3f)
                        }
                    };
                    parent.AddChild(mesh);
                    _meshes.Add(key, mesh);
                }
                if (mesh.MaterialOverride is StandardMaterial3D material)
                    material.ShadingMode = mode == ComponentRenderMode.Debug
                        ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel;
                var floor = SpatialCoordinateMath.Translate(mark.Cell.Center, mapper.SegmentSize, 0, 0, -.49);
                mesh.Position = mapper.ToRender(floor);
                var width = .12f + .025f * mark.Intensity;
                mesh.Scale = new Vector3(width, .008f, width * .8f) * mapper.UnitsPerTile;
            }
        }
        foreach (var key in _meshes.Keys.Where(k => !visible.Contains(k)).ToArray()) Remove(key);
    }

    private static double DistanceSquared(SpatialCoordinate a, SpatialCoordinate b, int size)
    {
        var (x,y,z) = SpatialCoordinateMath.RelativeTo(a, b, size);
        return x*x + y*y + z*z;
    }

    private void Remove((VoxelAddress Cell, uint Colour) key)
    {
        if (!_meshes.Remove(key, out var mesh)) return;
        mesh.GetParent()?.RemoveChild(mesh);
        mesh.QueueFree();
    }

    public void Clear()
    {
        foreach (var key in _meshes.Keys.ToArray()) Remove(key);
    }
}
