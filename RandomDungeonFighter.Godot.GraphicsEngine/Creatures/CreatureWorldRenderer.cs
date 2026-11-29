using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Bounded local visual residency. No legacy planar coordinate is interpreted as a physical position.</summary>
public sealed class CreatureWorldRenderer(Node3D parent, GameSession session, TerrainMaterialPalette palette,
    ISpeciesDefinitionService? species)
{
    private readonly Dictionary<EntityId, PrimitiveCreatureRig> _rigs = new();
    private const float DrawDistance = 24;

    public void Refresh(PhysicalPlayerView player, CreatureEntity? character, RenderCoordinateMapper mapper,
        CelestialBodyVisual? body)
    {
        var visible = new HashSet<EntityId>();
        if (character is not null && player.Context != PhysicalMovementContext.Underground)
        {
            var point = mapper.ToRender(player.Position);
            var up = Vector3.Up;
            if (player.Context == PhysicalMovementContext.Surface && body is not null)
                up = (point - body.RenderCenter(mapper)).Normalized();
            var east = Vector3.Up.Cross(up);
            if (east.LengthSquared() < .00001f) east = Vector3.Right;
            east = east.Normalized();
            var forward = up.Cross(east) * MathF.Cos(player.FacingAngle) + east * MathF.Sin(player.FacingAngle);
            Add(character, point, up, forward, mapper.UnitsPerTile, visible);
        }
        foreach (var state in session.SphereDigStates.Values)
        {
            foreach (var monster in state.Monsters.Concat(state.DeadMonsters))
            {
                if (!monster.UsesPhysicalPosition || !monster.Position.IsValid || !monster.IsActive || !monster.IsVisible ||
                    visible.Contains(monster.Id)) continue;
                var relative = SpatialCoordinateMath.RelativeTo(monster.Position, player.Position, mapper.SegmentSize);
                if (relative.X * relative.X + relative.Y * relative.Y + relative.Z * relative.Z > DrawDistance * DrawDistance)
                    continue;
                Add(monster, mapper.ToRender(monster.Position), Vector3.Up,
                    new Vector3(MathF.Sin(monster.FacingAngle), 0, MathF.Cos(monster.FacingAngle)),
                    mapper.UnitsPerTile, visible);
            }
        }
        foreach (var id in _rigs.Keys.Where(id => !visible.Contains(id)).ToArray()) Remove(id);
    }

    private void Add(CreatureEntity creature, Vector3 point, Vector3 up, Vector3 forward,
        float unitsPerTile, HashSet<EntityId> visible)
    {
        if (!_rigs.TryGetValue(creature.Id, out var rig) || !ReferenceEquals(rig.Creature, creature) || !rig.MatchesAnatomy())
        {
            Remove(creature.Id);
            rig = new PrimitiveCreatureRig(creature, palette, species?.GetDefinition(creature.SpeciesId));
            _rigs.Add(creature.Id, rig);
            parent.AddChild(rig.Root);
        }
        var radius = creature.CollisionRadius > 0 ? Math.Clamp(creature.CollisionRadius, .01f, .49f) : .35f;
        rig.Place(point, up, forward, radius * 2 * unitsPerTile);
        rig.ApplyPose(null);
        visible.Add(creature.Id);
    }

    private void Remove(EntityId id)
    {
        if (!_rigs.Remove(id, out var rig)) return;
        rig.Root.GetParent()?.RemoveChild(rig.Root);
        rig.Root.QueueFree();
    }

    public void Clear()
    {
        foreach (var id in _rigs.Keys.ToArray()) Remove(id);
    }
}
