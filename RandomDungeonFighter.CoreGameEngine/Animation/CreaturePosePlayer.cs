using RandomDungeonFighter.CoreGameEngine.Gameplay;
using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.Animation.Clips;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>Read-only locomotion input from the physical game session. Seconds are real frame time.</summary>
public readonly record struct CreatureMotionFrame(float Seconds, float SpeedTilesPerSecond, bool Grounded,
    float? JumpProgress = null, float? SwingProgress = null, int? KickSide=null,float? KickProgress=null,float? NodProgress=null)
{
    public Vector2? LocalTravel {get;init;}
    public bool Running {get;init;}
    public Vector3? LocalAim {get;init;}
    public float? SwingImpactFraction {get;init;}
    public PhysicalGroundState MotionState {get;init;}
    public float VerticalSpeed {get;init;}
}

public sealed record PhysicalActionPose(float Progress,EquippedGripAssessment? Grip)
{
    public Vector3? Direction {get;init;}
    public float? ImpactFraction {get;init;}
    public RandomDungeonFighter.CoreGameEngine.Items.Common.EntityId? WeaponId {get;init;}
}

/// <summary>Shared playback of canonical clips. Clip events are not gameplay commands.</summary>
public sealed class CreaturePosePlayer
{
    private readonly AnimationResolver _resolver = new();
    private readonly AnimationClip _idle, _walk;
    private readonly PortableCreatureAnimationContext _context;
    private AnimationClip? _swing;
    private readonly AnimationClip _nod;
    private readonly Dictionary<int,AnimationClip> _kicks=new();
    private string? _swingSignature;
    private readonly IReadOnlyList<RigPart> _parts;
    private AnimationLayer? _base;
    private bool _walking;
    public bool IsWalking => _walking;
    private readonly WalkTuning _tuning;
    private readonly NativeGaitPlayer _nativeGait;
    private readonly NativeVerticalPosePlayer _nativeVertical;
    public bool LandedThisFrame=>_nativeVertical.LandedThisFrame;
    public float WalkPhase=>_walking&&_base is not null?_base.CurrentTime/_walk.DurationSeconds:0;
    public float StrideMultiplier=>_walking?1-_tuning.StrideAmplitude*MathF.Cos(4*MathF.PI*WalkPhase):1;
    public float BobScale=>_walking?1-_tuning.BobAmplitude*MathF.Cos(4*MathF.PI*WalkPhase):1;
    public GroundContactInfo GroundContact { get; private set; } = GroundContactInfo.FullyAirborne;

    public CreaturePosePlayer(CreatureRigLayout layout,WalkTuning? tuning=null)
    {
        _tuning=tuning??new WalkTuning();
        _parts = layout.Parts;
        _nativeVertical=new NativeVerticalPosePlayer(_parts);
        _nativeGait=new NativeGaitPlayer(layout,_tuning);
        // Include severed slots in the clip indexing. Losing a left limb must
        // not renumber the remaining right limb or reset other pairs' gait.
        int Count(BodyPartType type) => _parts.Where(p => p.Part.PartType == type)
            .Select(p => p.PoseIndex + 1).DefaultIfEmpty(0).Max();
        _context = new PortableCreatureAnimationContext
        {
            ArmCount = Count(BodyPartType.UpperArm),
            LegCount = Count(BodyPartType.UpperLeg),
            HeadCount = Count(BodyPartType.Head),
            HandCount = Count(BodyPartType.Hand),
            TailCount = Count(BodyPartType.Tail),
            WingCount = Count(BodyPartType.Wing),
            Grip = GripStyle.None, ParticipatingHandSideIndexes = Array.Empty<int>()
        };
        _idle = new IdleClipFactory().Create(_context);
        _walk = new WalkClipFactory().Create(_context);
        _nod = new NodDungeonClipFactory().Create(_context);
    }

    public AnimationPose Step(CreatureMotionFrame frame, EquippedGripAssessment? grip = null)
    {
        if (!float.IsFinite(frame.Seconds) || frame.Seconds < 0)
            throw new ArgumentOutOfRangeException(nameof(frame));
        var speed = float.IsFinite(frame.SpeedTilesPerSecond) ? Math.Max(0, frame.SpeedTilesPerSecond) : 0;
        var walking = frame.Grounded && !frame.JumpProgress.HasValue && speed > .025f;
        if (_base is null || _walking != walking)
        {
            _resolver.RemoveLayer("locomotion");
            _base = new AnimationLayer { LayerId = "locomotion", Priority = 0,
                Clip = walking ? _walk : _idle, Weight = 1 };
            _resolver.AddLayer(_base);
            _walking = walking;
        }
        // Retain the legacy reference speed and bounded playback ratios.
        _base.PlaybackSpeed = walking ? Math.Clamp(speed / _tuning.ReferenceSpeed, .3f, 5f) : 1f;
        _resolver.UpdateLayers(frame.Seconds);
        var pose = _resolver.ResolveFinalPose();
        if (frame.JumpProgress is { } progress && float.IsFinite(progress))
            ApplyJump(pose, Math.Clamp(progress, 0, 1));
        if(frame.KickSide is { } side&&frame.KickProgress is { } kick&&float.IsFinite(kick))
            ApplyKick(pose,side,Math.Clamp(kick,0,1));
        GroundContact = ResolveGroundContact(pose, frame.Grounded && !frame.JumpProgress.HasValue);
        if (frame.SwingProgress is { } swing && float.IsFinite(swing) && grip is not null)
            ApplySwing(pose, grip, Math.Clamp(swing, 0, 1));
        if(frame.NodProgress is { } nod&&float.IsFinite(nod))
            ApplyAdditive(pose,_nod,Math.Clamp(nod,0,1));
        return pose;
    }

    /// <summary>Native locomotion and swing rotations for the physical host.
    /// Kick and nod retain their existing legacy samples until migrated.</summary>
    public NativeCreaturePose? SampleNativeLocomotion(CreatureMotionFrame frame,EquippedGripAssessment? grip)
    {
        var grounded=frame.Grounded&&!frame.JumpProgress.HasValue&&
            frame.MotionState is PhysicalGroundState.Unavailable or PhysicalGroundState.Grounded;
        var native=_nativeGait.Step(frame with {Grounded=grounded});
        _nativeVertical.Apply(native,frame with {Grounded=grounded});
        GroundContact=grounded?_nativeGait.GroundContact:GroundContactInfo.FullyAirborne;
        if(frame.SwingProgress is { } swing&&grip is not null)
            NativeSwingPose.Apply(native,_parts,grip,swing,frame.LocalAim,frame.SwingImpactFraction);
        if(grounded&&frame.KickSide is { } side&&frame.KickProgress.HasValue)
        {
            foreach(var p in _parts.Where(p=>p.PoseIndex==side&&
                p.Part.PartType is BodyPartType.UpperLeg or BodyPartType.LowerLeg or BodyPartType.Foot or BodyPartType.Toe))
                native.Remove(p.Part.PartType,p.PoseIndex);
            var states=_parts.Where(p=>p.Part.PartType==BodyPartType.UpperLeg).ToDictionary(p=>p.PoseIndex,
                p=>p.PoseIndex==side?LegPlantState.Lifted:GroundContact.GetLegState(p.PoseIndex));
            GroundContact=new GroundContactInfo(states);
        }
        if(frame.NodProgress.HasValue)
            foreach(var p in _parts.Where(p=>p.Part.PartType==BodyPartType.Head))
                native.Remove(p.Part.PartType,p.PoseIndex);
        return native;
    }

    private void ApplySwing(AnimationPose pose, EquippedGripAssessment grip, float progress)
    {
        var hands = grip.ParticipatingHandIds.Select(id => _parts.FirstOrDefault(p =>
                p.Part.ComponentId == id && p.Part.PartType == BodyPartType.Hand && !p.Part.IsSevered))
            .Where(p => p is not null).Select(p => p!.PoseIndex).Distinct().ToArray();
        if (hands.Length == 0 || grip.Style == GripStyle.None) return;
        var signature = grip.Style + ":" + string.Join(",", hands);
        if (_swing is null || _swingSignature != signature)
        {
            _swing = new SwingClipFactory().Create(_context with
            {
                Grip = grip.Style, ParticipatingHandSideIndexes = hands
            });
            _swingSignature = signature;
        }
        // Sample the authoritative swing phase, not a new animation timer.
        // Only replace sampled action tracks; the locomotion legs remain intact.
        var action = _swing.SamplePose(progress * _swing.DurationSeconds);
        foreach (var (key, value) in action.AllPoses)
            pose.SetPartPose(key.PartType, key.SideIndex, value.RotationRadians, value.OffsetX, value.OffsetY,
                value.PitchRadians, value.YawRadians, value.RollRadians);
    }

    private void ApplyKick(AnimationPose pose,int side,float progress)
    {
        if(side<0||side>=_context.LegCount)return;
        if(!_kicks.TryGetValue(side,out var clip))
            _kicks[side]=clip=new LegKickClipFactory().Create(_context,side);
        ApplyAdditive(pose,clip,progress);
    }

    private static void ApplyAdditive(AnimationPose pose,AnimationClip clip,float progress)
    {
        foreach(var (key,value) in clip.SamplePose(progress*clip.DurationSeconds).AllPoses)
        {
            pose.TryGetPartPose(key.PartType,key.SideIndex,out var prior);
            pose.SetPartPose(key.PartType,key.SideIndex,
                prior.RotationRadians+value.RotationRadians,prior.OffsetX+value.OffsetX,prior.OffsetY+value.OffsetY,
                prior.PitchRadians+value.PitchRadians,prior.YawRadians+value.YawRadians,prior.RollRadians+value.RollRadians);
        }
    }

    private void ApplyJump(AnimationPose pose, float progress)
    {
        // No additional body displacement: Core already applies the physical arc.
        var bend = MathF.Sin(progress * MathF.PI);
        foreach (var part in _parts)
        {
            var pitch = part.Part.PartType switch
            {
                BodyPartType.UpperLeg => .42f * bend,
                BodyPartType.LowerLeg => -.7f * bend,
                BodyPartType.Foot => .18f * bend,
                BodyPartType.UpperArm => -.30f * bend,
                _ => 0f
            };
            if (pitch != 0)
                pose.SetPartPose(part.Part.PartType, part.PoseIndex, 0, pitch: pitch);
        }
    }

    private GroundContactInfo ResolveGroundContact(AnimationPose pose, bool supported)
    {
        if (!supported) return GroundContactInfo.FullyAirborne;
        // Retain the existing side-parity contract, with any planted member of
        // a multi-leg side counting as planted. Exact per-foot IK is separate.
        LegPlantState State(int side)
        {
            var legs = _parts.Where(p => p.Part.PartType == BodyPartType.UpperLeg &&
                !p.Part.IsSevered && p.PoseIndex % 2 == side);
            return legs.Any(leg => !pose.TryGetPartPose(leg.Part.PartType, leg.PoseIndex, out var sample) ||
                MathF.Abs(sample.PitchRadians) <= .30f) ? LegPlantState.Planted : LegPlantState.Lifted;
        }
        return new GroundContactInfo(State(0), State(1));
    }
}
