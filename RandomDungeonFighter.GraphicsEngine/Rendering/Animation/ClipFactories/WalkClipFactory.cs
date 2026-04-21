using System;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using static RandomDungeonFighter.CoreGameEngine.Animation.AnimationEventId;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

/// <summary>
/// Generates a walk-cycle animation clip for any creature layout.
/// Asymmetric stance/swing legs, arms counter-swing with delayed forearms,
/// subtle torso weight roll, tails sway, wings flap; multi-leg pairs stagger via <see cref="LegPhase"/>.
/// </summary>
public sealed class WalkClipFactory : IAnimationClipFactory
{
    // ── Public timing (tests / callers) ─────────────────────────────────
    public const float StepDuration = 0.5f;
    public const float FullCycleDuration = StepDuration * 2f;

    // ── Amplitudes (radians / norm) ─────────────────────────────────────
    private const float LegSwingRad = MathF.PI / 18f;              // ~10 deg thigh plane
    private const float LegPitchRad = MathF.PI / 11f;              // ~16.4 deg thigh pitch
    private const float KneeFlexRad = MathF.PI / 10f;              // ~18 deg lower-leg pitch peak
    private const float FootPlaneRad = MathF.PI / 45f;             // ~4 deg ankle plane
    private const float FootPitchRad = MathF.PI / 36f;            // ~5 deg foot pitch

    private const float ArmSwingRad = MathF.PI / 13f;              // ~13.8 deg upper arm plane
    private const float ArmPitchRad = MathF.PI / 28f;             // ~6.4 deg upper arm pitch (depth)
    private const float LowerArmFollowRad = 8f * (MathF.PI / 180f);
    private const float HandDamp = 0.28f;

    private const float TorsoWeightRollRad = 3.2f * (MathF.PI / 180f); // ~3.2 deg peak lean
    private const float TorsoTwistRad = MathF.PI / 90f;             // ~2 deg in-plane (subtle)
    private const float HeadRollFollow = 0.28f;
    private const float HeadTwistFollow = 0.35f;

    private const float TailSwayRad = MathF.PI / 22.5f;
    private const float WingFlapRad = MathF.PI / 9f;

    /// <summary>Lower-arm keyframes lag upper arm by this fraction of a full cycle.</summary>
    private const float LowerArmPhaseLag = 0.055f / FullCycleDuration;

    /// <summary>Lower-leg curve lags upper leg in normalized cycle space.</summary>
    private const float LowerLegPhaseLag = 0.042f / FullCycleDuration;

    /// <summary>Foot curve lags upper leg slightly.</summary>
    private const float FootPhaseLag = 0.028f / FullCycleDuration;

    // Normalized cycle control points: u in [0,1], one full walk cycle (two steps).
    // Heel strikes at u=0 (left) and u=0.5 (right) for the reference phase; leg sign / pair offsets apply.
    private static readonly float[] WalkU =
    [
        0f, 0.07f, 0.18f, 0.28f, 0.42f, 0.50f, 0.58f, 0.70f, 0.82f, 0.93f, 1f
    ];

    // Thigh plane: negative ~ back/under body in stance, positive ~ swing forward.
    private static readonly float[] ThighPlaneNorm =
    [
        -0.38f, -0.62f, -0.92f, -0.88f, -0.72f, -0.22f, 0.38f, 0.96f, 0.52f, 0.08f, -0.38f
    ];

    private static readonly float[] ThighPitchNorm =
    [
        -0.28f, -0.40f, -0.52f, -0.48f, -0.38f, -0.12f, 0.22f, 0.88f, 0.48f, 0.10f, -0.28f
    ];

    // Knee: straighter in early stance, flexes through swing, settles before strike.
    private static readonly float[] ShinPitchNorm =
    [
        0.06f, 0.10f, 0.12f, 0.08f, 0.05f, 0.18f, 0.55f, 0.95f, 0.42f, 0.14f, 0.06f
    ];

    // Foot: quiet mid-stance, small motion in swing and around strike.
    private static readonly float[] FootPlaneNorm =
    [
        -0.12f, -0.08f, -0.05f, -0.04f, -0.03f, 0.10f, 0.35f, 0.55f, 0.22f, -0.08f, -0.12f
    ];

    private static readonly float[] FootPitchNorm =
    [
        -0.08f, -0.06f, -0.05f, -0.04f, -0.03f, 0.12f, 0.40f, 0.62f, 0.28f, -0.05f, -0.08f
    ];

    // Torso roll (+ = lean right): left load at u≈0, right load at u≈0.5.
    private static readonly float[] TorsoRollNorm =
    [
        -0.92f, -1f, -0.55f, -0.18f, 0.12f, 0.92f, 1f, 0.55f, 0.18f, -0.12f, -0.92f
    ];

    // Subtle in-plane twist (yaw in screen plane), not lateral sway.
    private static readonly float[] TorsoTwistNorm =
    [
        0f, 0.18f, 0.35f, 0.22f, 0f, -0.18f, -0.35f, -0.22f, 0f, 0.12f, 0f
    ];

    public AnimationClip Create(CreatureAnimationContext ctx)
    {
        var clip = new AnimationClip
        {
            ClipId = "walk",
            DurationSeconds = FullCycleDuration,
            IsLooping = true
        };

        AddTorsoTrack(clip);
        for (int h = 0; h < ctx.HeadCount; h++)
            AddHeadTrack(clip, h);

        for (int i = 0; i < ctx.LegCount; i++)
        {
            float legSign = (i % 2 == 0) ? 1f : -1f;
            float phaseFrac = LegPhase(i) / (MathF.PI * 2f);
            AddLegTracks(clip, i, legSign, phaseFrac);
        }

        for (int i = 0; i < ctx.ArmCount; i++)
        {
            float legSign = (i % 2 == 0) ? 1f : -1f;
            float phaseFrac = LegPhase(i) / (MathF.PI * 2f);
            AddArmTracks(clip, i, legSign, phaseFrac);
        }

        for (int t = 0; t < ctx.TailCount; t++)
            AddTailTrack(clip, t);

        for (int w = 0; w < ctx.WingCount; w++)
        {
            float sign = (w % 2 == 0) ? 1f : -1f;
            AddWingFlapTrack(clip, w, WingFlapRad * sign);
        }

        clip.AddEvent(new AnimationEvent { EventId = Footstep, TimeSeconds = 0f });
        clip.AddEvent(new AnimationEvent { EventId = Footstep, TimeSeconds = StepDuration });

        return clip;
    }

    private static void AddTorsoTrack(AnimationClip clip)
    {
        var track = new AnimationTrack { PartType = BodyPartType.Torso, SideIndex = 0 };
        for (int k = 0; k < WalkU.Length; k++)
        {
            float t = WalkU[k] * FullCycleDuration;
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Torso,
                SideIndex = 0,
                TimeSeconds = t,
                PlaneRotationRadians = TorsoTwistNorm[k] * TorsoTwistRad,
                ForeshorteningPitchRadians = 0f,
                SideTiltRadians = TorsoRollNorm[k] * TorsoWeightRollRad
            });
        }

        clip.AddTrack(track);
    }

    private static void AddHeadTrack(AnimationClip clip, int headIndex)
    {
        var track = new AnimationTrack { PartType = BodyPartType.Head, SideIndex = headIndex };
        for (int k = 0; k < WalkU.Length; k++)
        {
            float t = WalkU[k] * FullCycleDuration;
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Head,
                SideIndex = headIndex,
                TimeSeconds = t,
                PlaneRotationRadians = TorsoTwistNorm[k] * TorsoTwistRad * HeadTwistFollow,
                ForeshorteningPitchRadians = 0f,
                SideTiltRadians = TorsoRollNorm[k] * TorsoWeightRollRad * HeadRollFollow
            });
        }

        clip.AddTrack(track);
    }

    private static void AddLegTracks(AnimationClip clip, int sideIndex, float legSign, float phaseFrac)
    {
        AddSampledTrack(clip, BodyPartType.UpperLeg, sideIndex, WalkU, t =>
        {
            float u = Mod1(t / FullCycleDuration + phaseFrac);
            float p = Sample1D(WalkU, ThighPlaneNorm, u);
            float pitch = Sample1D(WalkU, ThighPitchNorm, u);
            return (legSign * LegSwingRad * p, legSign * LegPitchRad * pitch, 0f, 0f);
        });

        AddSampledTrack(clip, BodyPartType.LowerLeg, sideIndex, WalkU, t =>
        {
            float u = Mod1(t / FullCycleDuration + phaseFrac);
            float uLag = Mod1(u - LowerLegPhaseLag);
            float p = Sample1D(WalkU, ThighPlaneNorm, uLag) * 0.42f;
            float knee = Sample1D(WalkU, ShinPitchNorm, uLag);
            return (legSign * LegSwingRad * p, legSign * KneeFlexRad * knee, 0f, 0f);
        });

        AddSampledTrack(clip, BodyPartType.Foot, sideIndex, WalkU, t =>
        {
            float u = Mod1(t / FullCycleDuration + phaseFrac);
            float uLag = Mod1(u - FootPhaseLag);
            float pPlane = Sample1D(WalkU, FootPlaneNorm, uLag);
            float pPitch = Sample1D(WalkU, FootPitchNorm, uLag);
            return (legSign * FootPlaneRad * pPlane, legSign * FootPitchRad * pPitch, 0f, 0f);
        });
    }

    private static void AddArmTracks(AnimationClip clip, int sideIndex, float legSign, float phaseFrac)
    {
        // Same-side arm opposes the signed same-side leg swing (leg forward -> arm back).
        AddSampledTrack(clip, BodyPartType.UpperArm, sideIndex, WalkU, t =>
        {
            float u = Mod1(t / FullCycleDuration + phaseFrac);
            float f = Sample1D(WalkU, ThighPlaneNorm, u);
            float legPlaneSigned = legSign * f;
            float armPlane = -legPlaneSigned * ArmSwingRad;
            float armPitch = -legSign * Sample1D(WalkU, ThighPitchNorm, u) * 0.55f * ArmPitchRad;
            return (armPlane, armPitch, 0f, 0f);
        });

        AddSampledTrack(clip, BodyPartType.LowerArm, sideIndex, WalkU, t =>
        {
            float u = Mod1(t / FullCycleDuration + phaseFrac);
            float uLag = Mod1(u - LowerArmPhaseLag);
            float f = Sample1D(WalkU, ThighPlaneNorm, uLag);
            float legPlaneSigned = legSign * f;
            float armPlane = -legPlaneSigned * LowerArmFollowRad * 0.95f;
            float armPitch = -legSign * Sample1D(WalkU, ThighPitchNorm, uLag) * ArmPitchRad * 0.35f;
            return (armPlane, armPitch, 0f, 0f);
        });

        AddSampledTrack(clip, BodyPartType.Hand, sideIndex, WalkU, t =>
        {
            float u = Mod1(t / FullCycleDuration + phaseFrac);
            float f = Sample1D(WalkU, ThighPlaneNorm, u);
            float legPlaneSigned = legSign * f;
            float armPlane = -legPlaneSigned * ArmSwingRad * HandDamp;
            float armPitch = -legSign * Sample1D(WalkU, ThighPitchNorm, u) * ArmPitchRad * 0.22f;
            return (armPlane, armPitch, 0f, 0f);
        });
    }

    private static void AddTailTrack(AnimationClip clip, int sideIndex)
    {
        var track = new AnimationTrack { PartType = BodyPartType.Tail, SideIndex = sideIndex };
        float q = FullCycleDuration / 4f;
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Tail, SideIndex = sideIndex,
            TimeSeconds = 0f, PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Tail, SideIndex = sideIndex,
            TimeSeconds = q, PlaneRotationRadians = -TailSwayRad
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Tail, SideIndex = sideIndex,
            TimeSeconds = q * 2f, PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Tail, SideIndex = sideIndex,
            TimeSeconds = q * 3f, PlaneRotationRadians = TailSwayRad
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Tail, SideIndex = sideIndex,
            TimeSeconds = FullCycleDuration, PlaneRotationRadians = 0f
        });
        clip.AddTrack(track);
    }

    private static void AddWingFlapTrack(AnimationClip clip, int sideIndex, float amplitude)
    {
        var track = new AnimationTrack { PartType = BodyPartType.Wing, SideIndex = sideIndex };
        float halfPeriod = FullCycleDuration / 4f;

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Wing, SideIndex = sideIndex,
            TimeSeconds = 0f, PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Wing, SideIndex = sideIndex,
            TimeSeconds = halfPeriod, PlaneRotationRadians = amplitude
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Wing, SideIndex = sideIndex,
            TimeSeconds = halfPeriod * 2f, PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Wing, SideIndex = sideIndex,
            TimeSeconds = halfPeriod * 3f, PlaneRotationRadians = -amplitude
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Wing, SideIndex = sideIndex,
            TimeSeconds = FullCycleDuration, PlaneRotationRadians = 0f
        });

        clip.AddTrack(track);
    }

    /// <summary>
    /// Builds a track by sampling a curve at keyframe times (normalized positions in <paramref name="timesU"/>).
    /// </summary>
    private static void AddSampledTrack(
        AnimationClip clip,
        BodyPartType partType,
        int sideIndex,
        float[] timesU,
        Func<float, (float plane, float pitch, float ox, float oy)> sample)
    {
        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };
        foreach (float u in timesU)
        {
            float t = u * FullCycleDuration;
            var (plane, pitch, ox, oy) = sample(t);
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = t,
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch
            });
        }

        clip.AddTrack(track);
    }

    private static float Mod1(float x)
    {
        x %= 1f;
        if (x < 0f) x += 1f;
        return x;
    }

    /// <summary>Linear interpolate series (uKnots, values) at u in [0,1].</summary>
    private static float Sample1D(float[] uKnots, float[] values, float u)
    {
        u = Mod1(u);
        if (uKnots.Length == 0)
            return 0f;
        if (u <= uKnots[0])
            return values[0];
        if (u >= uKnots[^1])
            return values[^1];

        for (int i = 0; i < uKnots.Length - 1; i++)
        {
            if (u >= uKnots[i] && u <= uKnots[i + 1])
            {
                float t = (u - uKnots[i]) / (uKnots[i + 1] - uKnots[i]);
                return values[i] + (values[i + 1] - values[i]) * t;
            }
        }

        return values[^1];
    }

    /// <summary>
    /// Staggers leg phases for multi-legged creatures.
    /// Pair 0 (sides 0,1) has phase 0; pair 1 (sides 2,3) shifts by PI/6, etc.
    /// </summary>
    private static float LegPhase(int sideIndex)
    {
        return (sideIndex / 2) * MathF.PI / 6f;
    }
}
