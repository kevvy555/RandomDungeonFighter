using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation;

/// <summary>
/// Per-creature animation state manager. Owns the layer stack, resolver, and clip factories.
/// Manages walk/idle/swing/leg-kick transitions and fires animation events.
/// Caches generated clips per context signature to avoid GC pressure from repeated allocation.
/// </summary>
public sealed class CreatureAnimationController
{
    // ── Layer IDs ────────────────────────────────────────────────────────
    private const string BaseLayerId = "base";
    private const string ActionLayerId = "action";
    private const string LegKickLayerId = "legKick";

    // ── Clip type identifiers for caching ───────────────────────────────
    private const int ClipTypeWalk = 0;
    private const int ClipTypeIdle = 1;
    private const int ClipTypeSwing = 2;
    private const int ClipTypeDungeonHeadNod = 3;
    private const int ClipTypeLegKickRight = 4;
    private const int ClipTypeLegKickLeft = 5;
    private const int ClipTypeMiningInterruptRecover = 6;

    /// <summary>
    /// The walk speed (tiles/sec) that the walk clip's keyframe timing was authored for.
    /// Animation playback scales proportionally: double the speed = double the playback rate.
    /// </summary>
    private const float DefaultReferenceSpeedTilesPerSecond = 9f;

    private const float MinPlaybackRatio = 0.3f;
    private const float MaxPlaybackRatio = 5f;

    /// <summary>
    /// Fractional speed modulation per step: the body speeds up and slows down
    /// within each stride by +/- this fraction of the base speed.
    /// </summary>
    private const float DefaultStrideAmplitude = 0.12f;

    /// <summary>
    /// Fractional scale oscillation per step simulating vertical body bob.
    /// </summary>
    private const float DefaultBobAmplitude = 0.018f;

    private static float _referenceSpeedTilesPerSecond = DefaultReferenceSpeedTilesPerSecond;
    private static float _strideAmplitude = DefaultStrideAmplitude;
    private static float _bobAmplitude = DefaultBobAmplitude;

    /// <summary>
    /// The walk speed (tiles/sec) that the walk clip keyframe timing is authored for.
    /// Adjustable at runtime for walk sync tuning.
    /// </summary>
    public static float ReferenceSpeedTilesPerSecond
    {
        get => _referenceSpeedTilesPerSecond;
        set => _referenceSpeedTilesPerSecond = Math.Clamp(value, 1f, 20f);
    }

    /// <summary>
    /// Fractional stride speed modulation amplitude. Adjustable at runtime.
    /// </summary>
    public static float StrideAmplitude
    {
        get => _strideAmplitude;
        set => _strideAmplitude = Math.Clamp(value, 0f, 1f);
    }

    /// <summary>
    /// Fractional walk bob scale modulation amplitude. Adjustable at runtime.
    /// </summary>
    public static float BobAmplitude
    {
        get => _bobAmplitude;
        set => _bobAmplitude = Math.Clamp(value, 0f, 1f);
    }

    // ── Core state ──────────────────────────────────────────────────────
    private readonly AnimationResolver _resolver = new();
    private readonly WalkClipFactory _walkFactory = new();
    private readonly IdleClipFactory _idleFactory = new();
    private readonly SwingClipFactory _swingFactory = new();
    private readonly NodDungeonClipFactory _dungeonHeadNodFactory = new();
    private readonly LegKickClipFactory _legKickFactory = new();

    /// <summary>
    /// Clip cache keyed by (clipType, contextSignature). Avoids regenerating
    /// identical clips on every walk/idle/swing transition.
    /// </summary>
    private readonly Dictionary<(int ClipType, int Signature), AnimationClip> _clipCache = [];

    private CreatureAnimationContext _context;
    private int _contextSignature;
    private bool _isMoving;
    private bool _baseLayerIsWalk;
    private float _walkPlaybackRatio = 1f;
    private AttackId _currentAttackId = AttackId.Forward;

    /// <summary>
    /// When set, mining swings clamp the swing clip timeline so the limb pose stops forward motion (approximate wall contact).
    /// Expressed as normalized time in [0,1] relative to full swing clip duration.
    /// </summary>
    private float? _miningSwingNormalizedCap;

    /// <summary>
    /// Raised whenever an animation event fires (e.g., "impact", "footstep").
    /// </summary>
    public event Action<AnimationEvent>? OnAnimationEvent;

    /// <summary>
    /// Normalised walk cycle phase in [0, 1). Returns 0 when not walking.
    /// </summary>
    public float WalkCyclePhase
    {
        get
        {
            if (!_baseLayerIsWalk || !_resolver.TryGetLayer(BaseLayerId, out var layer))
                return 0f;
            return layer!.CurrentTime / layer.Clip.DurationSeconds;
        }
    }

    /// <summary>
    /// Per-frame speed multiplier derived from the walk cycle phase.
    /// Oscillates around 1.0 (two peaks per cycle, one per step).
    /// Returns 1.0 when not walking.
    /// </summary>
    public float StrideSpeedMultiplier
    {
        get
        {
            if (!_baseLayerIsWalk)
                return 1f;
            return 1f - StrideAmplitude * MathF.Cos(4f * MathF.PI * WalkCyclePhase);
        }
    }

    /// <summary>
    /// Per-frame body scale multiplier simulating vertical bob.
    /// Highest at mid-stance, lowest at heel-strike. Returns 1.0 when not walking.
    /// </summary>
    public float WalkBobScale
    {
        get
        {
            if (!_baseLayerIsWalk)
                return 1f;
            return 1f - BobAmplitude * MathF.Cos(4f * MathF.PI * WalkCyclePhase);
        }
    }

    /// <summary>
    /// Side indexes of hands used for the current weapon grip (from the last
    /// <see cref="Initialize"/> / <see cref="UpdateGrip"/>). Empty when unarmed or no grip.
    /// </summary>
    public IReadOnlyList<int> ParticipatingHandSideIndexes => _context.ParticipatingHandSideIndexes;

    /// <summary>
    /// Dominant hand side index selected from the current participating grip hands.
    /// </summary>
    public int DominantParticipatingHandSideIndex => _context.DominantParticipatingHandSideIndex;

    /// <summary>
    /// Creates a controller with default clip factories.
    /// Call <see cref="Initialize"/> before using.
    /// </summary>
    public CreatureAnimationController()
    {
        _context = new CreatureAnimationContext
        {
            ArmCount = 2,
            LegCount = 2,
            TailCount = 0,
            WingCount = 0,
            HeadCount = 1,
            HandCount = 2,
            Grip = GripStyle.None,
            ParticipatingHandSideIndexes = [],
            DominantParticipatingHandSideIndex = 0,
            AttackId = AttackId.Forward
        };
    }

    /// <summary>
    /// Initializes the controller with the creature's body configuration.
    /// Call this when the creature is first created or when its body changes (severance, etc.).
    /// </summary>
    /// <param name="parts">The creature's current body parts.</param>
    /// <param name="grip">Optional grip assessment for weapon holding.</param>
    public void Initialize(IReadOnlyList<BodyPartComponent> parts, GripAssessment? grip = null)
    {
        _context = CreatureAnimationContext.FromBodyParts(parts, grip);
        _contextSignature = ComputeContextSignature(_context);
        _clipCache.Clear();

        // Ensure there's always a base layer (idle by default)
        EnsureBaseLayer();
    }

    /// <summary>
    /// Updates the grip assessment (e.g., when a weapon is equipped or unequipped).
    /// </summary>
    public void UpdateGrip(GripAssessment? grip)
    {
        _context = _context with
        {
            Grip = grip?.Style ?? GripStyle.None,
            ParticipatingHandSideIndexes = grip?.ParticipatingHandSideIndexes ?? [],
            DominantParticipatingHandSideIndex = grip?.DominantParticipatingHandSideIndex ?? 0
        };
        var newSig = ComputeContextSignature(_context);
        if (newSig != _contextSignature)
        {
            _contextSignature = newSig;
            _clipCache.Clear();
        }
    }

    /// <summary>
    /// Sets whether the creature is currently moving. Transitions between walk and idle.
    /// </summary>
    public void SetMoving(bool isMoving)
    {
        if (_isMoving == isMoving)
            return;

        _isMoving = isMoving;
        EnsureBaseLayer();
    }

    /// <summary>
    /// Sets the creature's current movement speed in tiles/sec. The walk animation
    /// playback rate scales proportionally relative to <see cref="ReferenceSpeedTilesPerSecond"/>.
    /// Pass 0 when not moving (playback ratio stays at its last non-zero value so the
    /// walk-to-idle transition doesn't snap).
    /// </summary>
    public void SetMovementSpeed(float tilesPerSecond)
    {
        if (tilesPerSecond <= 0f)
            return;

        _walkPlaybackRatio = Math.Clamp(
            tilesPerSecond / ReferenceSpeedTilesPerSecond,
            MinPlaybackRatio,
            MaxPlaybackRatio);

        if (_baseLayerIsWalk && _resolver.TryGetLayer(BaseLayerId, out var layer))
            layer!.PlaybackSpeed = _walkPlaybackRatio;
    }

    /// <summary>
    /// Triggers a weapon swing animation. Replaces any existing action layer.
    /// The swing style is determined by the current grip context.
    /// </summary>
    /// <summary>True while the action layer is playing a swing clip (mining or combat).</summary>
    public bool IsActionSwingActive =>
        _resolver.TryGetLayer(ActionLayerId, out var layer) && layer is not null && layer.Weight > 0f;

    /// <summary>Normalized playback time of the action swing layer (0..1).</summary>
    public bool TryGetActionSwingNormalizedTime(out float normalizedTime01)
    {
        if (!_resolver.TryGetLayer(ActionLayerId, out var layer) || layer is null)
        {
            normalizedTime01 = 0f;
            return false;
        }

        var dur = Math.Max(1e-4f, layer.Clip.DurationSeconds);
        normalizedTime01 = Math.Clamp(layer.CurrentTime / dur, 0f, 1f);
        return true;
    }

    /// <summary>Starts a mining swing with no wall-impact cap (per-frame contact handles stops).</summary>
    public void PlayMiningSwingStrike(AttackId attackId)
    {
        PlaySwing(attackId, miningWallImpactNormalizedCap: null);
    }

    /// <summary>
    /// Freezes the strike at the current frame and plays a short blend from that pose back to idle.
    /// </summary>
    public void InterruptMiningSwingForWallHit(AttackId miningAttackId, AnimationPose? interruptPose = null)
    {
        _miningSwingNormalizedCap = null;
        if (!_resolver.TryGetLayer(ActionLayerId, out var layer) || layer is null)
            return;

        var strikePose = layer.SamplePose();
        layer.PlaybackSpeed = 0f;

        _context = _context with { AttackId = miningAttackId };
        _contextSignature = ComputeContextSignature(_context);
        var recoverClip = _swingFactory.BuildMiningInterruptRecoverClip(interruptPose ?? strikePose);
        _clipCache[(ClipTypeMiningInterruptRecover, _contextSignature)] = recoverClip;

        _resolver.RemoveLayer(ActionLayerId);
        _resolver.AddLayer(new AnimationLayer
        {
            LayerId = ActionLayerId,
            Priority = 10,
            Clip = recoverClip,
            Weight = 1.0f,
            PlaybackSpeed = 1.0f,
            BlendMode = AnimationBlendMode.Replace,
            AffectedParts = BodyPartMask.UpperBody(_context.ArmCount)
        });
    }

    public void PlaySwing(AttackId attackId = AttackId.Forward, float? miningWallImpactNormalizedCap = null)
    {
        if (_context.Grip == GripStyle.None)
        {
            _miningSwingNormalizedCap = null;
            return; // Nothing to swing
        }

        _miningSwingNormalizedCap = miningWallImpactNormalizedCap;

        if (_currentAttackId != attackId)
        {
            _currentAttackId = attackId;
            _context = _context with { AttackId = attackId };
            _contextSignature = ComputeContextSignature(_context);
            _clipCache.Clear();
        }

        var swingClip = GetOrCreateClip(ClipTypeSwing);

        // Remove any existing action layer
        _resolver.RemoveLayer(ActionLayerId);

        var actionLayer = new AnimationLayer
        {
            LayerId = ActionLayerId,
            Priority = 10, // Higher than base layer
            Clip = swingClip,
            Weight = 1.0f,
            PlaybackSpeed = 1.0f,
            BlendMode = AnimationBlendMode.Replace,
            AffectedParts = BodyPartMask.UpperBody(_context.ArmCount), // Cover all arms including multi-armed species
        };

        _resolver.AddLayer(actionLayer);
    }

    /// <summary>
    /// Clears mining wall-impact clamp and removes the swing action layer if present (same effect as <see cref="StopSwing"/> for swings).
    /// </summary>
    public void ClearMiningSwingWallClampAndStop()
    {
        _miningSwingNormalizedCap = null;
        _resolver.RemoveLayer(ActionLayerId);
    }

    /// <summary>
    /// Stops any active swing animation.
    /// </summary>
    public void StopSwing()
    {
        _miningSwingNormalizedCap = null;
        _resolver.RemoveLayer(ActionLayerId);
    }

    /// <summary>
    /// Plays the double head-nod gesture (forward twice, then neutral). Replaces any existing action layer.
    /// </summary>
    public void PlayDungeonHeadNod()
    {
        if (_context.HeadCount <= 0)
            return;

        _miningSwingNormalizedCap = null;
        var nodClip = GetOrCreateClip(ClipTypeDungeonHeadNod);
        _resolver.RemoveLayer(ActionLayerId);

        var actionLayer = new AnimationLayer
        {
            LayerId = ActionLayerId,
            Priority = 10,
            Clip = nodClip,
            Weight = 1.0f,
            PlaybackSpeed = 1.0f,
            BlendMode = AnimationBlendMode.Replace,
            AffectedParts = BodyPartMask.Heads(_context.HeadCount),
        };

        _resolver.AddLayer(actionLayer);
    }

    /// <summary>
    /// Plays an additive forward kick on the right leg (side index 1 on a biped). Blends on top of
    /// the current lower-body pose so walk or idle continues underneath.
    /// </summary>
    public void PlayRightLegKick()
    {
        PlayLegKickForSide(1);
    }

    /// <summary>
    /// Plays an additive forward kick on the left leg (side index 0 on a biped).
    /// </summary>
    public void PlayLeftLegKick()
    {
        PlayLegKickForSide(0);
    }

    private void PlayLegKickForSide(int legSideIndex)
    {
        if (_context.LegCount <= legSideIndex)
            return;

        int clipType = legSideIndex == 1 ? ClipTypeLegKickRight : ClipTypeLegKickLeft;
        var kickClip = GetOrCreateClip(clipType);

        _resolver.RemoveLayer(LegKickLayerId);

        var legMask = BodyPartMask.LegChain(legSideIndex);
        var legKickLayer = new AnimationLayer
        {
            LayerId = LegKickLayerId,
            Priority = 5,
            Clip = kickClip,
            Weight = 1.0f,
            PlaybackSpeed = 1.0f,
            BlendMode = AnimationBlendMode.Additive,
            AffectedParts = legMask,
        };

        _resolver.AddLayer(legKickLayer);
    }

    /// <summary>
    /// Advances all animation layers and collects triggered events.
    /// Call once per frame.
    /// </summary>
    /// <param name="deltaTime">Time elapsed since the last frame, in seconds.</param>
    public void Update(float deltaTime)
    {
        _resolver.UpdateLayers(deltaTime);
        ApplyMiningSwingWallClamp();

        // Fire triggered events
        foreach (var evt in _resolver.TriggeredEvents)
        {
            OnAnimationEvent?.Invoke(evt);
        }

        // Auto-remove finished action layers
        if (_resolver.TryGetLayer(ActionLayerId, out var actionLayer) && actionLayer!.IsFinished)
        {
            _miningSwingNormalizedCap = null;
            _resolver.RemoveLayer(ActionLayerId);
        }

        if (_resolver.TryGetLayer(LegKickLayerId, out var legKickLayer) && legKickLayer!.IsFinished)
            _resolver.RemoveLayer(LegKickLayerId);
    }

    /// <summary>
    /// Returns the current blended animation pose.
    /// Pass this to <see cref="JointPoseApplier"/> for hierarchical pivot accumulation.
    /// </summary>
    public AnimationPose GetCurrentPose()
    {
        return _resolver.ResolveFinalPose();
    }

    // ── Internal helpers ─────────────────────────────────────────────────

    private void ApplyMiningSwingWallClamp()
    {
        if (_miningSwingNormalizedCap is not { } cap)
            return;

        if (!_resolver.TryGetLayer(ActionLayerId, out var layer) || layer is null)
        {
            _miningSwingNormalizedCap = null;
            return;
        }

        var dur = Math.Max(1e-4f, layer.Clip.DurationSeconds);
        var maxT = dur * Math.Clamp(cap, 0.02f, 1f);
        if (layer.CurrentTime >= maxT)
        {
            layer.CurrentTime = maxT;
            layer.PlaybackSpeed = 0f;
        }
    }

    private AnimationClip GetOrCreateClip(int clipType)
    {
        var key = (clipType, _contextSignature);
        if (_clipCache.TryGetValue(key, out var cached))
            return cached;

        var clip = clipType switch
        {
            ClipTypeWalk  => _walkFactory.Create(_context),
            ClipTypeIdle  => _idleFactory.Create(_context),
            ClipTypeSwing => _swingFactory.Create(_context),
            ClipTypeDungeonHeadNod => _dungeonHeadNodFactory.Create(_context),
            ClipTypeLegKickRight => _legKickFactory.Create(_context, 1),
            ClipTypeLegKickLeft  => _legKickFactory.Create(_context, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(clipType))
        };

        _clipCache[key] = clip;
        return clip;
    }

    private void EnsureBaseLayer()
    {
        bool needsWalk = _isMoving;

        // Already in the correct state
        if (_resolver.TryGetLayer(BaseLayerId, out _) && _baseLayerIsWalk == needsWalk)
            return;

        // Remove old base layer and create the appropriate one
        _resolver.RemoveLayer(BaseLayerId);

        AnimationClip baseClip = needsWalk
            ? GetOrCreateClip(ClipTypeWalk)
            : GetOrCreateClip(ClipTypeIdle);

        var baseLayer = new AnimationLayer
        {
            LayerId = BaseLayerId,
            Priority = 0, // Lowest priority
            Clip = baseClip,
            Weight = 1.0f,
            PlaybackSpeed = needsWalk ? _walkPlaybackRatio : 1.0f,
            BlendMode = AnimationBlendMode.Replace,
            AffectedParts = null, // Affects all parts
        };

        _resolver.AddLayer(baseLayer);
        _baseLayerIsWalk = needsWalk;
    }

    /// <summary>
    /// Computes a hash from the context's structural properties (limb counts + grip)
    /// so that clips can be cached and reused when the context hasn't changed.
    /// </summary>
    private static int ComputeContextSignature(CreatureAnimationContext ctx)
    {
        return HashCode.Combine(
            ctx.ArmCount, ctx.LegCount, ctx.TailCount,
            ctx.WingCount, ctx.HeadCount, ctx.HandCount,
            ctx.Grip,
            (int)ctx.AttackId);
    }
}
