using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.World;

/// <summary>Visual rings at canonical generated entrances, not replacement stair geometry.</summary>
public sealed class SurfaceEntryRenderer
{
    private readonly List<(SpatialCoordinate Position, Vector3 Up, Node3D Node)> _entries = new();
    public SurfaceEntryRenderer(Node3D root, GameSession session, IEnumerable<CelestialBodyVisual> bodies, int size)
    {
        var ring = new TorusMesh { InnerRadius = .5f, OuterRadius = .8f };
        var material = new StandardMaterial3D
        {
            AlbedoColor = new Color(.85f,.65f,.2f),
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
        };
        foreach (var body in bodies)
        {
            var state = session.GetDigState(body.Id);
            if (state is null) continue;
            foreach (var entry in state.SurfaceEntryPositions)
            {
                var position = VoxelAddress.FromAbsolute(entry.AbsX,entry.AbsY,entry.AbsZ,size).Center;
                var radial = SpatialCoordinateMath.RelativeTo(position,body.Center,size);
                var up = RenderCoordinateMapper.DirectionToRender(new Vector3((float)radial.X,(float)radial.Y,(float)radial.Z)).Normalized();
                if (up.LengthSquared() < .01f) up = Vector3.Up;
                var node = new MeshInstance3D { Mesh = ring, MaterialOverride = material };
                root.AddChild(node);
                _entries.Add((position,up,node));
            }
        }
    }

    public void Update(PhysicalPlayerView player, RenderCoordinateMapper mapper)
    {
        foreach (var (position,up,node) in _entries)
        {
            var center = mapper.ToRender(position);
            node.Visible = player.Context != PhysicalMovementContext.Underground &&
                center.DistanceSquaredTo(mapper.ToRender(player.Position)) < 40*40*mapper.UnitsPerTile*mapper.UnitsPerTile;
            if (!node.Visible) continue;
            node.Position = center + up*.55f*mapper.UnitsPerTile;
            node.Basis = new Basis(new Quaternion(Vector3.Up,up)).Scaled(Vector3.One*mapper.UnitsPerTile);
        }
    }
}
