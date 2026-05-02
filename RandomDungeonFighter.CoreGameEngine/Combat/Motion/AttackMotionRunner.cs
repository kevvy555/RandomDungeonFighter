using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>
/// Advances attack motion over wall-clock time; produces facing delta and hit-resolve gates.
/// Does not call combat resolve itself (scene/service passes samples into combat).
/// </summary>
public sealed class AttackMotionRunner
{
    private readonly AttackMotionScript _script;
    private readonly float _totalDurationSeconds;
    private readonly float _startFacingRadians;
    private readonly float _startX;
    private readonly float _startY;

    private float _elapsedSeconds;
    private float _previousElapsedSeconds;

    /// <summary>Defenders successfully struck this attack (for ContinuousOncePerTarget).</summary>
    public HashSet<EntityId> AlreadyHitDefenderIds { get; } = new();

    private readonly bool[] _singlePolicyConsumedPerPhase;

    public AttackMotionRunner(AttackMotionScript script, float totalDurationSeconds, float startFacingRadians,
        float startWorldXTiles, float startWorldYTiles)
    {
        _script = script ?? throw new ArgumentNullException(nameof(script));
        _totalDurationSeconds = MathF.Max(1e-4f, totalDurationSeconds);
        _startFacingRadians = startFacingRadians;
        _startX = startWorldXTiles;
        _startY = startWorldYTiles;
        _singlePolicyConsumedPerPhase = new bool[script.Phases.Count];
    }

    public AttackMotionScript Script => _script;
    public float TotalDurationSeconds => _totalDurationSeconds;
    public float StartFacingRadians => _startFacingRadians;
    public float StartX => _startX;
    public float StartY => _startY;

    public float ElapsedSeconds => _elapsedSeconds;
    public bool Completed => _elapsedSeconds >= _totalDurationSeconds - 1e-5f;

    /// <summary>Normalized 0..1 along entire attack.</summary>
    public float NormalizedTime01 => Math.Clamp(_elapsedSeconds / _totalDurationSeconds, 0f, 1f);

    /// <summary>
    /// Advances time and returns sampling state for this frame. Call combat resolve when <see cref="AttackMotionTickResult.ShouldResolveHits"/> is true.
    /// </summary>
    public AttackMotionTickResult Tick(float deltaSeconds)
    {
        _previousElapsedSeconds = _elapsedSeconds;
        _elapsedSeconds = MathF.Min(_elapsedSeconds + MathF.Max(0f, deltaSeconds), _totalDurationSeconds);

        var t = NormalizedTime01;
        LocatePhase(t, out var phaseIndex, out var phaseLocalT, out var phase);

        var motion = LerpMotion(phase.MotionStart, phase.MotionEnd, phaseLocalT);
        var posture = LerpPosture(phase.PostureStart, phase.PostureEnd, phaseLocalT);

        var facing = _startFacingRadians + motion.FacingDeltaRadians;
        var (wx, wy) = ApplyTranslationTiles(_startX, _startY, _startFacingRadians, motion.OffsetForwardTiles, motion.OffsetSideTiles);

        var resolve = ShouldResolveHitsFrame(phaseIndex, phase);

        var done = Completed;

        return new AttackMotionTickResult(
            PhaseIndex: phaseIndex,
            Phase: phase,
            PhaseLocalT: phaseLocalT,
            WorldXTiles: wx,
            WorldYTiles: wy,
            FacingRadians: facing,
            Posture: posture,
            ShapeGeometry: phase.Geometry,
            SwingShape: phase.Shape,
            ShouldResolveHits: resolve,
            Completed: done);
    }

    /// <summary>Snap attacker state when the attack completes (facing should match runner end sample).</summary>
    public void GetCompletionFacingPosition(out float facingRadians, out float worldX, out float worldY)
    {
        _elapsedSeconds = _totalDurationSeconds;
        LocatePhase(1f, out _, out var u, out var phase);
        var motion = LerpMotion(phase.MotionStart, phase.MotionEnd, u);
        facingRadians = _startFacingRadians + motion.FacingDeltaRadians;
        (worldX, worldY) = ApplyTranslationTiles(_startX, _startY, _startFacingRadians, motion.OffsetForwardTiles, motion.OffsetSideTiles);
    }

    private void LocatePhase(float normalizedTime01, out int phaseIndex, out float phaseLocalT, out AttackMotionPhase phase)
    {
        float acc = 0f;
        for (var i = 0; i < _script.Phases.Count; i++)
        {
            var p = _script.Phases[i];
            var next = acc + p.DurationFraction;
            if (normalizedTime01 <= next + 1e-6f || i == _script.Phases.Count - 1)
            {
                phaseIndex = i;
                var span = MathF.Max(1e-6f, p.DurationFraction);
                phaseLocalT = Math.Clamp((normalizedTime01 - acc) / span, 0f, 1f);
                phase = p;
                return;
            }

            acc = next;
        }

        phaseIndex = _script.Phases.Count - 1;
        phaseLocalT = 1f;
        phase = _script.Phases[^1];
    }

    private float PhaseAbsoluteStartSeconds(int phaseIndex)
    {
        float t = 0f;
        for (var j = 0; j < phaseIndex; j++)
            t += _script.Phases[j].DurationFraction * _totalDurationSeconds;
        return t;
    }

    private float PhaseAbsoluteEndSeconds(int phaseIndex) =>
        PhaseAbsoluteStartSeconds(phaseIndex) + _script.Phases[phaseIndex].DurationFraction * _totalDurationSeconds;

    private bool ShouldResolveHitsFrame(int phaseIndex, AttackMotionPhase phase)
    {
        var phaseStart = PhaseAbsoluteStartSeconds(phaseIndex);
        var phaseEnd = PhaseAbsoluteEndSeconds(phaseIndex);
        var inPhase = _elapsedSeconds >= phaseStart - 1e-5f && _elapsedSeconds <= phaseEnd + 1e-5f;

        switch (phase.HitPolicy)
        {
            case HitPolicy.None:
                return false;
            case HitPolicy.ContinuousOncePerTarget:
            case HitPolicy.ContinuousMultiHit:
                return inPhase;
            case HitPolicy.SingleAtPhaseStart:
                if (_singlePolicyConsumedPerPhase[phaseIndex]) return false;
                if (_previousElapsedSeconds < phaseStart + 1e-5f && _elapsedSeconds >= phaseStart - 1e-5f)
                {
                    _singlePolicyConsumedPerPhase[phaseIndex] = true;
                    return true;
                }

                return false;
            case HitPolicy.SingleAtPhaseMid:
                if (_singlePolicyConsumedPerPhase[phaseIndex]) return false;
                var mid = phaseStart + _script.Phases[phaseIndex].DurationFraction * _totalDurationSeconds * 0.5f;
                if (_previousElapsedSeconds < mid && _elapsedSeconds >= mid - 1e-5f)
                {
                    _singlePolicyConsumedPerPhase[phaseIndex] = true;
                    return true;
                }

                return false;
            case HitPolicy.SingleAtPhaseEnd:
                if (_singlePolicyConsumedPerPhase[phaseIndex]) return false;
                if (_previousElapsedSeconds < phaseEnd && _elapsedSeconds >= phaseEnd - 1e-5f)
                {
                    _singlePolicyConsumedPerPhase[phaseIndex] = true;
                    return true;
                }

                return false;
            default:
                return false;
        }
    }

    private static MotionDelta LerpMotion(MotionDelta a, MotionDelta b, float u)
    {
        return new MotionDelta(
            a.OffsetForwardTiles + (b.OffsetForwardTiles - a.OffsetForwardTiles) * u,
            a.OffsetSideTiles + (b.OffsetSideTiles - a.OffsetSideTiles) * u,
            a.FacingDeltaRadians + (b.FacingDeltaRadians - a.FacingDeltaRadians) * u);
    }

    private static PostureModifier LerpPosture(PostureModifier a, PostureModifier b, float u) =>
        new(
            a.HeightLiftMetres + (b.HeightLiftMetres - a.HeightLiftMetres) * u,
            a.HeightScale + (b.HeightScale - a.HeightScale) * u);

    /// <summary>Move from start along attack-start forward (+forward) and side (left positive).</summary>
    private static (float x, float y) ApplyTranslationTiles(float startX, float startY, float startFacing,
        float forwardTiles, float sideTiles)
    {
        var fx = MathF.Sin(startFacing);
        var fy = -MathF.Cos(startFacing);
        var sx = -fy;
        var sy = fx;
        return (startX + forwardTiles * fx + sideTiles * sx, startY + forwardTiles * fy + sideTiles * sy);
    }
}

/// <summary>Per-frame sample from <see cref="AttackMotionRunner"/>.</summary>
public readonly record struct AttackMotionTickResult(
    int PhaseIndex,
    AttackMotionPhase Phase,
    float PhaseLocalT,
    float WorldXTiles,
    float WorldYTiles,
    float FacingRadians,
    PostureModifier Posture,
    MeleeShapeGeometry ShapeGeometry,
    MeleeSwingShape SwingShape,
    bool ShouldResolveHits,
    bool Completed);
