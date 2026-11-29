using Godot;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.Godot.GraphicsEngine.World;
using NumericsVector = System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.Creatures;

/// <summary>One native joint and primitive per external component. All state is read from Core.</summary>
public sealed class PrimitiveCreatureRig
{
    private sealed record Joint(RigPart Layout, Node3D Node, MeshInstance3D Mesh, StandardMaterial3D Material);
    private readonly Dictionary<EntityId, Joint> _joints = new();
    private readonly CreatureRigLayout _layout;
    private readonly Node3D _center = new();
    private readonly TerrainMaterialPalette _palette;
    private readonly IReadOnlyDictionary<BodyPartType, JointConstraint> _constraints;
    private readonly float _torsoWidth;
    private readonly CreaturePosePlayer _posePlayer;
    private readonly CreatureEquipmentVisuals? _equipment;
    private readonly Func<EntityId, ItemInstance?>? _resolveItem;
    private readonly GripAssessmentService _grips = new();
    public Node3D Root { get; } = new();
    public CreatureEntity Creature { get; }

    public PrimitiveCreatureRig(CreatureEntity creature, TerrainMaterialPalette palette, SpeciesDefinition? species,
        Func<EntityId, ItemInstance?>? resolveItem = null)
    {
        Creature = creature;
        _resolveItem = resolveItem;
        _palette = palette;
        _layout = CreatureRigLayout.Build(creature.BodyParts);
        _posePlayer = new CreaturePosePlayer(_layout);
        if (resolveItem is not null) _equipment = new CreatureEquipmentVisuals(palette, resolveItem);
        _torsoWidth = _layout.Parts.FirstOrDefault(p => p.Part.PartType == BodyPartType.Torso)?.Size.X ?? 1;
        _constraints = ResolveConstraints(species);
        Root.AddChild(_center);
        _center.Position = -Convert(_layout.BoundsCenter);
        foreach (var part in _layout.Parts) BuildJoint(part);
    }

    public bool MatchesAnatomy() =>
        Creature.BodyParts.Where(p => !p.IsOrgan).Select(p => p.ComponentId)
            .ToHashSet().SetEquals(_joints.Keys) &&
        Creature.BodyParts.Where(p => !p.IsOrgan).All(p => ReferenceEquals(p, _joints[p.ComponentId].Layout.Part));

    public void Place(Vector3 position, Vector3 up, Vector3 forward, float extent)
    {
        Root.Position = position;
        if (up.LengthSquared() < .00001f) up = Vector3.Up;
        up = up.Normalized();
        forward -= up * forward.Dot(up);
        if (forward.LengthSquared() < .00001f)
            forward = Math.Abs(up.Dot(Vector3.Forward)) < .99f ? Vector3.Forward : Vector3.Right;
        forward = (forward - up * forward.Dot(up)).Normalized();
        var right = up.Cross(forward).Normalized();
        Root.Basis = new Basis(right, up, forward);
        // Until the physical collision solver supports anatomical dimensions,
        // fit the visual envelope to its existing occupied-cell clearance.
        var factor = _layout.LargestExtent > 0 ? extent / _layout.LargestExtent : 1f;
        Root.Scale = Vector3.One * factor;
        _center.Rotation = Creature.IsDead ? new Vector3(MathF.PI / 2, 0, 0) : Vector3.Zero;
        _center.Position = -(_center.Basis * Convert(_layout.BoundsCenter));
    }

    public void Advance(CreatureMotionFrame frame)
    {
        var grip = frame.SwingProgress.HasValue && _resolveItem is not null
            ? _grips.AssessEquipped(Creature, _resolveItem) : null;
        ApplyPose(Creature.IsDead ? null : _posePlayer.Step(frame, grip));
        if (!Creature.IsDead && frame.Grounded && !frame.JumpProgress.HasValue)
            AlignPlantedFeet();
    }

    private void AlignPlantedFeet()
    {
        if (!Root.IsInsideTree()) return;
        var bottoms = new List<float>();
        foreach (var joint in _joints.Values)
        {
            if (!joint.Node.Visible || joint.Layout.Part.PartType != BodyPartType.Foot ||
                _posePlayer.GroundContact.GetLegState(joint.Layout.PoseIndex) != LegPlantState.Planted)
                continue;
            // Primitive feet are boxes in mesh-local unit coordinates.
            // Measure the posed corners in the unscaled rig frame.
            for (var x = -1; x <= 1; x += 2)
            for (var y = -1; y <= 1; y += 2)
            for (var z = -1; z <= 1; z += 2)
                bottoms.Add(Root.ToLocal(joint.Mesh.ToGlobal(new Vector3(x,y,z) * .5f)).Y);
        }
        _center.Position += Vector3.Up * FootContactAlignment.Offset(bottoms, _layout.LargestExtent);
    }

    public void ApplyPose(AnimationPose? pose)
    {
        foreach (var joint in _joints.Values)
        {
            var part = joint.Layout.Part;
            var attached = joint.Layout.ParentId is { } id
                ? _joints[id].Node.Visible
                : AnatomicalHierarchy.GetParentType(part.PartType) is null;
            joint.Node.Visible = attached && !part.IsSevered;
            var sample = pose is not null && pose.TryGetPartPose(part.PartType, joint.Layout.PoseIndex, out var value)
                ? value : default;
            _constraints.TryGetValue(part.PartType, out var constraint);
            var mapped = JointPoseMapping.Resolve(sample, constraint, _torsoWidth);
            joint.Node.Position = Convert(joint.Layout.Pivot + mapped.Translation);
            joint.Node.Rotation = Creature.IsDead ? Vector3.Zero : Convert(mapped.Rotation);
            var color = _palette.GetColor(part.MaterialId);
            if (Creature.IsDead)
                color = Creature.DeathState?.Stage switch
                {
                    DecayStage.Skeleton => new Color(.78f,.75f,.65f),
                    DecayStage.Rotten => color.Lerp(new Color(.32f,.38f,.16f), .65f),
                    _ => color.Darkened(.35f)
                };
            else if (part.CurrentWound != WoundSeverity.None)
                color = color.Lerp(new Color(.65f,.12f,.1f), (int)part.CurrentWound * .15f);
            joint.Material.AlbedoColor = color;
        }
        _equipment?.Refresh(_joints.Values.Select(j => (j.Layout, j.Node)));
    }

    private void BuildJoint(RigPart part)
    {
        var node = new Node3D { Name = "Part_" + part.Part.ComponentId.Value.ToString("N"),
            Position = Convert(part.Pivot) };
        var parent = part.ParentId is { } id ? _joints[id].Node : _center;
        parent.AddChild(node);
        var material = new StandardMaterial3D { AlbedoColor = _palette.GetColor(part.Part.MaterialId) };
        var size = Convert(part.Size);
        Mesh mesh = part.Part.PartType is BodyPartType.Head or BodyPartType.Eye or BodyPartType.Shoulder
            ? new SphereMesh { Radius = .5f, Height = 1, RadialSegments = 8, Rings = 4 }
            : new BoxMesh { Size = Vector3.One };
        var instance = new MeshInstance3D { Mesh = mesh, Position = Convert(part.MeshCenter),
            Scale = size, MaterialOverride = material };
        node.AddChild(instance);
        _joints.Add(part.Part.ComponentId, new Joint(part, node, instance, material));
    }

    private static IReadOnlyDictionary<BodyPartType, JointConstraint> ResolveConstraints(SpeciesDefinition? species)
    {
        var result = new Dictionary<BodyPartType, JointConstraint>(JointConstraint.HumanoidDefaults);
        if (species is not null) Add(species.BodyPartSlots);
        return result;
        void Add(IEnumerable<BodyPartSlotTemplate> slots)
        {
            foreach (var slot in slots)
            {
                if (slot.JointConstraint is { } constraint) result[slot.PartType] = constraint;
                if (slot.SubParts is { } children) Add(children);
            }
        }
    }

    private static Vector3 Convert(NumericsVector v) => new(v.X,v.Y,v.Z);
}
