using RandomDungeonFighter.CoreGameEngine.Input;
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
    private sealed record Joint(RigPart Layout, Node3D Node, MeshInstance3D Mesh, StandardMaterial3D Material,Texture2D? Texture);
    private readonly Dictionary<EntityId, Joint> _joints = new();
    private readonly CreatureRigLayout _layout;
    private readonly Node3D _center = new();
    private readonly TerrainMaterialPalette _palette;
    private readonly SpeciesDefinition? _species;
    private readonly CreaturePosePlayer _posePlayer;
    private readonly CreatureEquipmentVisuals? _equipment;
    private readonly Func<EntityId, ItemInstance?>? _resolveItem;
    private readonly GripAssessmentService _grips = new();
    private readonly bool _firstPerson;
    private readonly CorpseBloodVisuals _corpseBlood;
    private readonly Node3D _bloodRoot=new();
    private ComponentRenderMode _bodyMode=ComponentRenderMode.FullGraphics,_bloodMode=ComponentRenderMode.FullGraphics;
    public Node3D Root { get; } = new();
    public CreatureEntity Creature { get; }
    public IEnumerable<(BodyPartComponent Part,MeshInstance3D Mesh)> InspectionMeshes =>
        _joints.Values.Select(j=>(j.Layout.Part,j.Mesh));
    public bool ShowEquipment {get;set;}=true;

    public PrimitiveCreatureRig(CreatureEntity creature, TerrainMaterialPalette palette, SpeciesDefinition? species,
        Func<EntityId, ItemInstance?>? resolveItem = null,bool firstPerson=false)
    {
        _firstPerson=firstPerson;
        Root.AddChild(_bloodRoot);
        _corpseBlood=new CorpseBloodVisuals(_bloodRoot);
        Creature = creature;
        _resolveItem = resolveItem;
        _palette = palette;
        _layout = CreatureRigLayout.Build(creature.BodyParts);
        _posePlayer = new CreaturePosePlayer(_layout);
        if (resolveItem is not null) _equipment = new CreatureEquipmentVisuals(palette, resolveItem,creature,firstPerson);
        _species = species;
        Root.AddChild(_center);
        _center.Position = -Convert(_layout.BoundsCenter);
        foreach (var part in _layout.Parts) BuildJoint(part);
    }

    public void SetRenderModes(ComponentRenderMode body,ComponentRenderMode blood)
    {
        _bodyMode=body;_bloodMode=blood;
        _center.Visible=body!=ComponentRenderMode.Invisible;
        _bloodRoot.Visible=blood!=ComponentRenderMode.Invisible;
        _corpseBlood.SetDebug(blood==ComponentRenderMode.Debug);
    }

    public bool MatchesAnatomy() =>
        Creature.BodyParts.Where(p => !p.IsOrgan).Select(p => p.ComponentId)
            .ToHashSet().SetEquals(_joints.Keys) &&
        Creature.BodyParts.Where(p => !p.IsOrgan).All(p => ReferenceEquals(p, _joints[p.ComponentId].Layout.Part));

    public void Place(Vector3 position, Vector3 up, Vector3 forward, float extent)
        =>PlaceAtScale(position,up,forward,_layout.LargestExtent>0?extent/_layout.LargestExtent:1f);

    /// <summary>World projection of Core's tiles-per-metre scale, converted to render units.</summary>
    public void PlaceAtScale(Vector3 position,Vector3 up,Vector3 forward,float factor)
    {
        if(!float.IsFinite(factor)||factor<=0)throw new ArgumentOutOfRangeException(nameof(factor));
        Root.Position = position;
        if (up.LengthSquared() < .00001f) up = Vector3.Up;
        up = up.Normalized();
        forward -= up * forward.Dot(up);
        if (forward.LengthSquared() < .00001f)
            forward = Math.Abs(up.Dot(Vector3.Forward)) < .99f ? Vector3.Forward : Vector3.Right;
        forward = (forward - up * forward.Dot(up)).Normalized();
        var right = up.Cross(forward).Normalized();
        Root.Basis = new Basis(right, up, forward);
        Root.Scale = Vector3.One * factor;
        _center.Rotation = Creature.IsDead ? new Vector3(MathF.PI / 2, 0, 0) : Vector3.Zero;
        _center.Position = -(_center.Basis * Convert(_layout.BoundsCenter));
    }

    public void Advance(CreatureMotionFrame frame)
    {
        var grip = frame.SwingProgress.HasValue && _resolveItem is not null
            ? _grips.AssessEquipped(Creature, _resolveItem) : null;
        var pose=Creature.IsDead?null:_posePlayer.Step(frame,grip);
        var native=Creature.IsDead?null:_posePlayer.SampleNativeLocomotion(frame,grip);
        ApplySnapshot(PhysicalRigSnapshot.Create(Creature,_layout,_species,pose,
            _posePlayer.GroundContact,frame.KickSide,bobScale:_posePlayer.BobScale,nativePose:native));
    }

    public void ApplyPose(AnimationPose? pose) =>
        ApplySnapshot(PhysicalRigSnapshot.Create(Creature,_layout,_species,pose));

    public void ApplySnapshot(PhysicalRigSnapshot snapshot)
    {
        _center.Rotation=snapshot.IsDead?new Vector3(MathF.PI/2,0,0):Vector3.Zero;
        _center.Position=Convert(snapshot.CenterOffset);
        _center.Scale=new Vector3(1,snapshot.BobScale,1);
        var detached=_layout.GetDetachedPartIds();
        foreach(var sample in snapshot.Joints)
        {
            var part=sample.Layout.Part;
            if(!_joints.TryGetValue(part.ComponentId,out var joint))continue;
            joint.Node.Visible=sample.Visible&&!detached.Contains(part.ComponentId);
            if(_firstPerson)joint.Mesh.Visible=part.PartType is BodyPartType.UpperArm or BodyPartType.LowerArm or BodyPartType.Hand or BodyPartType.Finger||
                snapshot.KickSide==sample.Layout.PoseIndex&&part.PartType is BodyPartType.UpperLeg or BodyPartType.LowerLeg or BodyPartType.Foot;
            joint.Node.Position=Convert(joint.Layout.Pivot+sample.Local.Translation);
            joint.Node.Rotation=Convert(sample.Local.Rotation);
            var textured=_bodyMode==ComponentRenderMode.FullGraphics&&joint.Texture is not null;
            joint.Material.AlbedoTexture=textured?joint.Texture:null;
            var color = textured?Colors.White:_palette.GetColor(part.MaterialId);
            if (Creature.IsDead)
                color = Creature.DeathState?.Stage switch
                {
                    DecayStage.Skeleton => new Color(.78f,.75f,.65f),
                    DecayStage.Rotten => color.Lerp(new Color(.32f,.38f,.16f), .65f),
                    _ => color.Darkened(.35f)
                };
            else if (_bloodMode!=ComponentRenderMode.Invisible&&part.CurrentWound != WoundSeverity.None)
                color = color.Lerp(CorpseBloodVisuals.BloodColor(Creature.Blood.BloodColorPacked), Math.Clamp((int)part.CurrentWound * .15f,0,1));
            joint.Material.AlbedoColor = _bodyMode==ComponentRenderMode.Debug?color.Lerp(new Color(.95f,.4f,.75f),.65f):color;
            joint.Material.ShadingMode=_bodyMode==ComponentRenderMode.Debug
                ?BaseMaterial3D.ShadingModeEnum.Unshaded:BaseMaterial3D.ShadingModeEnum.PerPixel;
        }
        _equipment?.Refresh(ShowEquipment?_joints.Values.Select(j => (j.Layout, j.Node)):
            Enumerable.Empty<(RigPart,Node3D)>(),snapshot.KickSide);
        if(!_firstPerson)_corpseBlood.Refresh(Creature,_layout.LargestExtent);
    }

    // Used only by the isolated limb-inspection preview. Hiding a primitive
    // must not hide its children or alter the canonical joint visibility.
    public void SetInspectionMeshVisible(EntityId id,bool visible)
    {
        if(_joints.TryGetValue(id,out var joint))joint.Mesh.Visible=visible;
    }

    public void SetInspectionColor(EntityId id,Color color,bool selected)
    {
        if(!_joints.TryGetValue(id,out var joint))return;
        joint.Material.AlbedoTexture=null;
        joint.Material.AlbedoColor=color;
        joint.Material.Transparency=color.A<.99f?BaseMaterial3D.TransparencyEnum.Alpha:BaseMaterial3D.TransparencyEnum.Disabled;
        joint.Material.EmissionEnabled=selected;
        joint.Material.Emission=new Color(.75f,.48f,.12f);
        joint.Material.EmissionEnergyMultiplier=selected?.45f:0;
    }

    private void BuildJoint(RigPart part)
    {
        var node = new Node3D { Name = "Part_" + part.Part.ComponentId.Value.ToString("N"),
            Position = Convert(part.Pivot) };
        var parent = part.ParentId is { } id ? _joints[id].Node : _center;
        parent.AddChild(node);
        var material = new StandardMaterial3D { AlbedoColor = _palette.GetColor(part.Part.MaterialId) };
        var size = Convert(part.Size);
        var rounded=PhysicalRigSnapshot.IsRounded(part.Part.PartType);
        var textures=_palette.CreatureTextures;
        var texture=textures?.Get(Creature.SpeciesId,part.Part.PartType,rounded);
        var mesh=_palette.CreatureMesh(part.Part.PartType,texture is not null);
        var instance = new MeshInstance3D { Mesh = mesh, Position = Convert(part.MeshCenter),
            Scale = size, MaterialOverride = material,
            Visible = !_firstPerson || part.Part.PartType is BodyPartType.UpperArm or BodyPartType.LowerArm or BodyPartType.Hand or BodyPartType.Finger };
        node.AddChild(instance);
        _joints.Add(part.Part.ComponentId, new Joint(part, node, instance, material,texture));
    }

    private static Vector3 Convert(NumericsVector v) => new(v.X,v.Y,v.Z);
}
