using RandomDungeonFighter.CoreGameEngine.Input;
using RandomDungeonFighter.CoreGameEngine.Animation;
using Godot;
using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.World;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>Bounded local visual residency. No legacy planar coordinate is interpreted as a physical position.</summary>
public sealed class CreatureWorldRenderer(Node3D parent, GameSession session, TerrainMaterialPalette palette,
    ISpeciesDefinitionService? species, Func<EntityId, ItemInstance?>? resolveItem, Func<EntityId,PhysicalRigSnapshot?>? resolvePose = null)
{
    private readonly Dictionary<EntityId, PrimitiveCreatureRig> _rigs = new();
    private readonly Dictionary<EntityId, SpatialCoordinate> _previousPositions = new();
    private const float DrawDistance = 24;
    public PhysicalRenderState RenderState {get;set;}=new();

    public void Refresh(PhysicalPlayerView player, CreatureEntity? character, RenderCoordinateMapper mapper,
        CelestialBodyVisual? body, CreatureMotionFrame frame, WorldVolumeQueries queries, (long Segment,int Local)? upperLayer=null,bool showPlayer=true)
    {
        var visible = new HashSet<EntityId>();
        if (character is not null && showPlayer)
        {
            var point = mapper.ToRender(player.Position);
            var up = Vector3.Up;
            if (player.Context == PhysicalMovementContext.Surface && body is not null)
                up = WorldCameraPose.SurfaceUp(point,body.RenderCenter(mapper));
            var forward = player.Context == PhysicalMovementContext.Surface
                ? WorldCameraPose.SurfaceLookDirection(up,player.FacingAngle,0)
                : WorldCameraPose.LookDirection(player.FacingAngle,0);
            Add(character, point, up, forward, mapper.UnitsPerTile, visible, frame);
        }
        // Only the current body's underground creatures can be nearby.
        // Space has no converted surface monsters at this checkpoint.
        var state = body is null || player.Context == PhysicalMovementContext.Space ? null : session.GetDigState(body.Id);
        if (state is not null)
        {
            foreach (var monster in state.Monsters.Concat(state.DeadMonsters))
            {
                if (!monster.UsesPhysicalPosition || !monster.Position.IsValid || !monster.IsActive || !monster.IsVisible ||
                    visible.Contains(monster.Id)) continue;
                var relative = SpatialCoordinateMath.RelativeTo(monster.Position, player.Position, mapper.SegmentSize);
                if (!WorldCutaway.Includes(monster.Position,mapper.SegmentSize,upperLayer)) continue;
                if (relative.X * relative.X + relative.Y * relative.Y + relative.Z * relative.Z > DrawDistance * DrawDistance)
                    continue;
                var speed = 0f;
                if (frame.Seconds > 0 && _previousPositions.TryGetValue(monster.Id, out var previous))
                {
                    var delta = SpatialCoordinateMath.RelativeTo(monster.Position, previous, mapper.SegmentSize);
                    speed = (float)(Math.Sqrt(delta.X * delta.X + delta.Y * delta.Y) / frame.Seconds);
                }
                var radius = monster.CollisionRadius > 0 ? Math.Min(monster.CollisionRadius, .49f) : .35f;
                var foot = SpatialCoordinateMath.Translate(monster.Position, mapper.SegmentSize, 0, 0, -radius);
                var grounded = queries.HasSupport(foot, 0, 0, -1, .025);
                float? swing = monster.SwingTimer > 0 && monster.SwingDuration > 0
                    ? Math.Clamp(1 - monster.SwingTimer / monster.SwingDuration, 0, 1) : null;
                var anchor=monster.IsDead?(resolvePose?.Invoke(monster.Id) is {IsDead:true,UsesAnatomicalScale:true} corpse
                    ?PhysicalCorpseStacks.PosePosition(state,monster,mapper.SegmentSize,corpse.Scale)
                    :PhysicalCorpseStacks.PosePosition(state,monster,mapper.SegmentSize)):monster.Position;
                var facing=monster.IsDead?monster.DeathState?.FacingAngleAtDeath??monster.FacingAngle:monster.FacingAngle;
                Add(monster, mapper.ToRender(anchor), Vector3.Up,
                    new Vector3(MathF.Sin(facing), 0, MathF.Cos(facing)),
                    mapper.UnitsPerTile, visible, new CreatureMotionFrame(frame.Seconds, speed, grounded, SwingProgress: swing));
                _previousPositions[monster.Id] = monster.Position;
            }
        }
        foreach (var id in _rigs.Keys.Where(id => !visible.Contains(id)).ToArray()) Remove(id);
    }

    private void Add(CreatureEntity creature, Vector3 point, Vector3 up, Vector3 forward,
        float unitsPerTile, HashSet<EntityId> visible, CreatureMotionFrame frame)
    {
        if (!_rigs.TryGetValue(creature.Id, out var rig) || !ReferenceEquals(rig.Creature, creature) || !rig.MatchesAnatomy())
        {
            Remove(creature.Id);
            rig = new PrimitiveCreatureRig(creature, palette, species?.GetDefinition(creature.SpeciesId), resolveItem);
            _rigs.Add(creature.Id, rig);
            parent.AddChild(rig.Root);
        }
        var radius = creature.CollisionRadius > 0 ? Math.Clamp(creature.CollisionRadius, .01f, .49f) : .35f;
        rig.SetRenderModes(creature.IsDead?RenderState.Corpses:RenderState.Creatures,RenderState.Blood);
        if(resolvePose?.Invoke(creature.Id) is { } snapshot && snapshot.IsDead==creature.IsDead)
        {
            if(snapshot.Layout.LargestExtent>0)rig.PlaceAtScale(point,up,forward,snapshot.Scale*unitsPerTile);
            else rig.Place(point,up,forward,radius*2*unitsPerTile);
            rig.ApplySnapshot(snapshot);
        }
        else
        {
            rig.Place(point,up,forward,radius*2*unitsPerTile);
            rig.Advance(frame);
        }
        visible.Add(creature.Id);
    }

    private void Remove(EntityId id)
    {
        _previousPositions.Remove(id);
        if (!_rigs.Remove(id, out var rig)) return;
        rig.Root.GetParent()?.RemoveChild(rig.Root);
        rig.Root.QueueFree();
    }

    public void Clear()
    {
        foreach (var id in _rigs.Keys.ToArray()) Remove(id);
    }
}
