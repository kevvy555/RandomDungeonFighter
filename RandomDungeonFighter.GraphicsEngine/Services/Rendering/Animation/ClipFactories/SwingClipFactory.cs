using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using static RandomDungeonFighter.CoreGameEngine.Animation.AnimationEventId;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

/// <summary>
/// Generates a weapon-swing animation clip. The swing arc, duration, and
/// participating body parts adapt to the current <see cref="GripStyle"/>,
/// <see cref="AttackId"/>, and the number of arms on the creature.
/// </summary>
public sealed class SwingClipFactory : IAnimationClipFactory
{
    // ── Per-grip tuning ─────────────────────────────────────────────────
    private static readonly Dictionary<GripStyle, SwingProfile> Profiles = new()
    {
        [GripStyle.OneHandLight]  = new(0.20f,  80f, 0.25f),
        [GripStyle.OneHandMedium] = new(0.25f,  90f, 0.30f),
        [GripStyle.OneHandHeavy]  = new(0.30f, 120f, 0.40f),
        [GripStyle.TwoHandLight]  = new(0.30f, 100f, 0.30f),
        [GripStyle.TwoHandHeavy]  = new(0.40f, 140f, 0.40f),
        [GripStyle.DualWield]     = new(0.25f,  80f, 0.25f),
        [GripStyle.TripleWield]   = new(0.25f,  80f, 0.25f),
    };

    /// <summary>Forward overhead cleave is longer than the side-swing baseline.</summary>
    public const float ForwardDurationMultiplier = 1.45f;

    /// <summary>Normalized time of impact along the forward clip (0..1).</summary>
    public const float ForwardImpactPhase = 0.52f;

    /// <summary>Side horizontal sweep is shorter than forward cleave but longer than raw profile duration.</summary>
    public const float SideDurationMultiplier = 1.32f;

    /// <summary>Normalized time of impact along the side clip (0..1).</summary>
    public const float SideImpactPhase = 0.52f;

    /// <summary>Whirl is longer than forward cleave (extend + full spin + recover).</summary>
    public const float WhirlDurationMultiplier = 2.05f;

    /// <summary>Mining angled swing: diagonal raise from upper-right, drive forward into wall.</summary>
    public const float MiningAngledDurationMultiplier = 3.00f;

    /// <summary>Impact time within the mining angled clip (arm reaches wall at ~55% of clip duration).</summary>
    public const float MiningAngledImpactPhase = 0.55f;

    /// <summary>Mining overhead swing: arms rise symmetrically overhead then push straight out.</summary>
    public const float MiningOverheadDurationMultiplier = 3.20f;

    /// <summary>Presentation-only scale for mining swing clip length (mirrors Core <see cref="SwingMotionDuration.MiningPresentationDurationScale"/>).</summary>
    public const float MiningPresentationDurationScale = SwingMotionDuration.MiningPresentationDurationScale;

    /// <summary>Impact time within the mining overhead clip (arms fully extended at ~58% of clip duration).</summary>
    public const float MiningOverheadImpactPhase = 0.58f;

    /// <summary>
    /// The foreshortening pitch applied to each arm segment (UpperArm, LowerArm, Hand) at the impact
    /// keyframe of the MiningAngled clip. Used by the OBB builder to match the visual foreshortening.
    /// </summary>
    internal const float MiningAngledImpactArmPitchRad = MathF.PI / 5f;

    /// <summary>
    /// The foreshortening pitch applied to each arm segment (UpperArm, LowerArm, Hand) at the impact
    /// keyframe of the MiningOverhead clip. Used by the OBB builder to match the visual foreshortening.
    /// </summary>
    internal const float MiningOverheadImpactArmPitchRad = MathF.PI / 4.2f;

    /// <summary>Normalized whirl layout; matches Core <see cref="AttackMotionScripts"/> phase fractions.</summary>
    public const float WhirlExtendEndPhase01 = 0.18f;

    /// <summary>End of spin phase (extend + spin); recover follows.</summary>
    public const float WhirlSpinEndPhase01 = 0.78f;

    /// <summary>Primary impact cue during spin (mid-spin).</summary>
    public const float WhirlImpactPhase01 =
        WhirlExtendEndPhase01 + (WhirlSpinEndPhase01 - WhirlExtendEndPhase01) * 0.5f;

    private readonly record struct SwingProfile(float Duration, float ArcDeg, float WindupRatio);

    /// <summary>Returns the base profile duration for a given grip style. For use in unit tests only.</summary>
    internal static float GetProfileDuration(GripStyle grip) =>
        Profiles.TryGetValue(grip, out var p) ? p.Duration : 0.25f;

    /// <summary>Mining presentation length in seconds (matches clip <see cref="AnimationClip.DurationSeconds"/> for the same inputs).</summary>
    internal static float GetMiningSwingDurationSeconds(
        GripStyle grip,
        AttackId miningAttackId,
        int participatingHandCount = 1) =>
        SwingMotionDuration.ComputeMiningPresentationSeconds(miningAttackId, grip, participatingHandCount);

    public AnimationClip Create(CreatureAnimationContext ctx)
    {
        if (!Profiles.TryGetValue(ctx.Grip, out var profile))
            profile = Profiles[GripStyle.OneHandMedium];

        return ctx.AttackId switch
        {
            AttackId.Forward => BuildForwardOverheadCleaveClip(ctx, profile),
            AttackId.Side => BuildSideHorizontalSweepClip(ctx, profile),
            AttackId.Whirl => BuildWhirlClip(ctx, profile),
            AttackId.MiningAngled => BuildMiningAngledClip(ctx, profile),
            AttackId.MiningOverhead => BuildMiningOverheadClip(ctx, profile),
            _ => BuildForwardOverheadCleaveClip(ctx, profile)
        };
    }

    private static AnimationClip BuildWhirlClip(CreatureAnimationContext ctx, SwingProfile profile)
    {
        float baseDuration = profile.Duration * WhirlDurationMultiplier;
        var hands = ctx.ParticipatingHandSideIndexes;

        float clipDuration = baseDuration;
        if (ctx.Grip == GripStyle.DualWield && hands.Count > 1)
            clipDuration = baseDuration + (hands.Count - 1) * profile.Duration * 0.45f;

        float impactTime = clipDuration * WhirlImpactPhase01;
        if (impactTime >= clipDuration)
            impactTime = clipDuration * WhirlImpactPhase01;

        var clip = new AnimationClip
        {
            ClipId = $"swing_{ctx.Grip}_whirl",
            DurationSeconds = clipDuration,
            IsLooping = false
        };

        float arcRad = MathHelper.ToRadians(profile.ArcDeg) * 1.2f;
        float sweepSign = GetPrimaryWeaponSweepSign(ctx);
        float extendEnd = clipDuration * WhirlExtendEndPhase01;
        float spinEnd = clipDuration * WhirlSpinEndPhase01;

        AddTorsoWhirlTrack(clip, clipDuration, extendEnd, spinEnd, impactTime, sweepSign);
        AddHeadWhirlTrack(clip, clipDuration, extendEnd, spinEnd, impactTime, sweepSign);

        if (ctx.Grip == GripStyle.DualWield)
        {
            for (int i = 0; i < hands.Count; i++)
            {
                float phaseShift = i * profile.Duration * 0.45f;
                AddWhirlArmChain(clip, hands[i], baseDuration, clipDuration, extendEnd, spinEnd, impactTime, arcRad, sweepSign,
                    isSecondaryHand: i > 0, handSignFlip: i > 0 ? -1f : 1f, timePhaseShift: phaseShift,
                    lowerLagSec: 0.028f * baseDuration, handLagSec: 0.046f * baseDuration);
            }
        }
        else
        {
            foreach (var handSide in hands)
            {
                AddWhirlArmChain(clip, handSide, baseDuration, clipDuration, extendEnd, spinEnd, impactTime, arcRad, sweepSign,
                    isSecondaryHand: false, handSignFlip: 1f, timePhaseShift: 0f,
                    lowerLagSec: 0.028f * baseDuration, handLagSec: 0.046f * baseDuration);
            }
        }

        TryAddFreeArmWhirlCounterpose(clip, ctx, baseDuration, clipDuration, extendEnd, spinEnd, impactTime, arcRad, sweepSign);

        clip.AddEvent(new AnimationEvent { EventId = SwingStart, TimeSeconds = 0f });
        clip.AddEvent(new AnimationEvent { EventId = WhirlExtendEnd, TimeSeconds = extendEnd });
        clip.AddEvent(new AnimationEvent { EventId = Impact, TimeSeconds = impactTime });
        clip.AddEvent(new AnimationEvent { EventId = WhirlSpinEnd, TimeSeconds = spinEnd });
        clip.AddEvent(new AnimationEvent { EventId = SwingEnd, TimeSeconds = clipDuration });

        return clip;
    }

    private static void AddTorsoWhirlTrack(
        AnimationClip clip, float T, float extendEnd, float spinEnd, float impactTime, float sweepSign)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Torso, SideIndex = side };

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Torso,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float d8 = 8f * (MathF.PI / 180f);
        float spinMid = extendEnd + (spinEnd - extendEnd) * 0.5f;

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(T * 0.08f, sweepSign * -d8 * 0.35f, sweepSign * -0.012f, -0.014f, 0f, sweepSign * -d8 * 0.25f, sweepSign * -d8 * 0.3f);
        K(extendEnd * 0.95f, sweepSign * -d8 * 0.45f, sweepSign * -0.022f, -0.018f, 0f, sweepSign * -d8 * 0.35f, sweepSign * -d8 * 0.42f);
        K(extendEnd, 0f, sweepSign * -0.028f, -0.012f, 0f, sweepSign * -d8 * 0.22f, sweepSign * -d8 * 0.28f);
        K(spinMid, sweepSign * d8 * 0.25f, sweepSign * 0.015f, 0.008f, 0f, sweepSign * d8 * 0.18f, sweepSign * d8 * 0.15f);
        K(impactTime, sweepSign * d8 * 0.22f, sweepSign * 0.020f, 0.008f, 0f, sweepSign * d8 * 0.20f, sweepSign * d8 * 0.18f);
        K(spinEnd, sweepSign * d8 * 0.12f, sweepSign * 0.010f, 0.004f, 0f, sweepSign * d8 * 0.10f, sweepSign * d8 * 0.08f);
        K(T * 0.88f, sweepSign * d8 * 0.06f, sweepSign * 0.004f, 0f, 0f, sweepSign * d8 * 0.05f, sweepSign * d8 * 0.04f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddHeadWhirlTrack(
        AnimationClip clip, float T, float extendEnd, float spinEnd, float impactTime, float sweepSign)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Head, SideIndex = side };
        const float f = 0.46f;
        float lag = T * 0.028f;

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Head,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float d6 = 6f * (MathF.PI / 180f) * f;

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(extendEnd * 0.85f + lag, sweepSign * -d6 * 0.4f, sweepSign * -0.010f * f, -0.008f * f, 0f, sweepSign * -d6 * 0.32f, sweepSign * -d6 * 0.38f);
        K(extendEnd + lag, 0f, sweepSign * -0.012f * f, -0.006f * f, 0f, sweepSign * -d6 * 0.22f, sweepSign * -d6 * 0.28f);
        K(impactTime + lag * 0.4f, sweepSign * d6 * 0.35f, sweepSign * 0.014f * f, 0.006f * f, 0f, sweepSign * d6 * 0.28f, sweepSign * d6 * 0.24f);
        K(spinEnd + lag * 0.2f, sweepSign * d6 * 0.22f, sweepSign * 0.010f * f, 0.004f * f, 0f, sweepSign * d6 * 0.18f, sweepSign * d6 * 0.15f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddWhirlArmChain(
        AnimationClip clip, int sideIndex,
        float baseDuration, float clipDuration, float extendEnd, float spinEnd, float impactTime,
        float arcRad, float sweepSign, bool isSecondaryHand, float handSignFlip,
        float timePhaseShift, float lowerLagSec, float handLagSec)
    {
        float halfArcMag = arcRad * 0.55f * handSignFlip;
        float T = clipDuration;

        AddWhirlPartTrack(clip, BodyPartType.UpperArm, sideIndex, baseDuration, T, extendEnd, spinEnd, impactTime, halfArcMag, sweepSign,
            timePhaseShift, lagSec: 0f, isSecondaryHand);
        AddWhirlPartTrack(clip, BodyPartType.LowerArm, sideIndex, baseDuration, T, extendEnd, spinEnd, impactTime, halfArcMag * 0.68f, sweepSign,
            timePhaseShift, lagSec: lowerLagSec, isSecondaryHand);
        AddWhirlPartTrack(clip, BodyPartType.Hand, sideIndex, baseDuration, T, extendEnd, spinEnd, impactTime, halfArcMag * 0.42f, sweepSign,
            timePhaseShift, lagSec: handLagSec, isSecondaryHand);
        AddWhirlFingerTrack(clip, sideIndex, baseDuration, T, extendEnd, spinEnd, impactTime, timePhaseShift);
    }

    private static void AddWhirlPartTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float baseDuration, float clipDuration, float extendEnd, float spinEnd, float impactTime,
        float halfArcMag, float sweepSign, float timePhaseShift, float lagSec, bool isSecondaryHand)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift + lagSec, T);

        float secondaryTwist = isSecondaryHand ? sweepSign * -0.09f * Math.Abs(halfArcMag) : 0f;
        float spinRotShare = sweepSign * MathF.PI * 2f * 0.35f;

        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        void Kf(float time, float rot, float ox, float oy, float pitch)
        {
            float clamped = Math.Clamp(time, 0f, T);
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = clamped,
                PlaneRotationRadians = rot + secondaryTwist,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch
            });
        }

        float mag = Math.Abs(halfArcMag);
        float te = Math.Min(extendEnd + timePhaseShift * 0.5f, T);
        float ts = Math.Min(spinEnd + timePhaseShift * 0.15f, T);

        Kf(t(0f), 0f, 0f, 0f, 0f);
        Kf(t(0.06f), sweepSign * (-mag * 0.12f), sweepSign * (-0.08f * mag), -0.004f, MathF.PI / 18f);
        Kf(te * 0.92f, sweepSign * (mag * 0.72f), sweepSign * (0.26f * mag), 0.008f, MathF.PI / 12f);
        Kf(te, sweepSign * (mag * 0.88f), sweepSign * (0.30f * mag), 0.012f, MathF.PI / 10f);
        float spinMid = extendEnd + (spinEnd - extendEnd) * 0.5f;
        Kf(Math.Min(spinMid + timePhaseShift * 0.05f, ts), sweepSign * (mag * 0.55f) + spinRotShare * 0.62f,
            sweepSign * (0.22f * mag), 0.006f, MathF.PI / 11f);
        Kf(Math.Min(impactTime + lagSec * 0.2f, ts), sweepSign * (mag * 0.62f) + spinRotShare * 0.72f,
            sweepSign * (0.24f * mag), 0.008f, MathF.PI / 10.5f);
        Kf(ts, sweepSign * (mag * 0.35f) + spinRotShare * 1.05f, sweepSign * (0.14f * mag), 0.004f, MathF.PI / 12f);
        Kf(T * 0.92f, sweepSign * (mag * 0.08f), sweepSign * (0.04f * mag), 0f, MathF.PI / 16f);
        Kf(T, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddWhirlFingerTrack(
        AnimationClip clip, int sideIndex, float baseDuration, float clipDuration,
        float extendEnd, float spinEnd, float impactTime, float timePhaseShift)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift, T);

        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = sideIndex };
        float tWind = t(0.28f);
        float tImpactKey = Math.Min(Math.Max(impactTime + timePhaseShift * 0.12f, tWind + 1e-4f), T);
        float tSpin = Math.Min(spinEnd + timePhaseShift * 0.1f, T);

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = t(0f), PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tWind, PlaneRotationRadians = 0.28f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tImpactKey,
            PlaneRotationRadians = -0.09f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tSpin,
            PlaneRotationRadians = 0.05f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = T, PlaneRotationRadians = 0f
        });

        clip.AddTrack(track);
    }

    private static void TryAddFreeArmWhirlCounterpose(
        AnimationClip clip, CreatureAnimationContext ctx,
        float baseDuration, float clipDuration, float extendEnd, float spinEnd, float impactTime,
        float arcRad, float sweepSign)
    {
        var freeSideNullable = TryGetFreeArmSide(ctx);
        if (!freeSideNullable.HasValue)
            return;

        int freeSide = freeSideNullable.Value;
        float mag = arcRad * 0.26f;
        float oppose = -sweepSign * (freeSide % 2 == 0 ? 1f : -1f);

        float t0 = 0f;
        float tGuard = baseDuration * 0.16f;
        float tWide = extendEnd * 0.85f;
        float tStrike = impactTime;
        float tFollow = spinEnd * 0.92f;
        float tEnd = clipDuration;

        float peakRot = mag * oppose;

        AddSimpleArmCounterTrack(clip, BodyPartType.UpperArm, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.05f, tStrike, tFollow, tEnd,
            peakRot * 1.05f);
        AddSimpleArmCounterTrack(clip, BodyPartType.LowerArm, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.05f, tStrike, tFollow, tEnd,
            peakRot * 0.62f);
        AddSimpleArmCounterTrack(clip, BodyPartType.Hand, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.05f, tStrike, tFollow, tEnd,
            peakRot * 0.40f);

        AddFingerCounterTrack(clip, freeSide, t0, tWide, tStrike, tEnd);
    }

    private static AnimationClip BuildSideHorizontalSweepClip(CreatureAnimationContext ctx, SwingProfile profile)
    {
        float baseDuration = profile.Duration * SideDurationMultiplier;
        var hands = ctx.ParticipatingHandSideIndexes;

        float clipDuration = baseDuration;
        if (ctx.Grip == GripStyle.DualWield && hands.Count > 1)
            clipDuration = baseDuration + (hands.Count - 1) * profile.Duration * 0.4f;

        float impactTime = baseDuration * SideImpactPhase;
        if (impactTime >= clipDuration)
            impactTime = clipDuration * 0.52f;

        var clip = new AnimationClip
        {
            ClipId = $"swing_{ctx.Grip}_side",
            DurationSeconds = clipDuration,
            IsLooping = false
        };

        // Horizontal sweep: ensure ~180° arc so wind-up to follow-through reads as a full half-turn (Core facing owns strike plane).
        float profileArcRad = MathHelper.ToRadians(profile.ArcDeg) * 1.38f;
        float arcRad = MathF.Max(profileArcRad, MathF.PI);
        float sweepSign = GetPrimaryWeaponSweepSign(ctx);

        AddTorsoSideSweepTrack(clip, clipDuration, impactTime, sweepSign);
        AddHeadSideSweepTrack(clip, clipDuration, impactTime, sweepSign);

        if (ctx.Grip == GripStyle.DualWield)
        {
            for (int i = 0; i < hands.Count; i++)
            {
                float phaseShift = i * profile.Duration * 0.4f;
                AddSideSweepArmChain(clip, hands[i], baseDuration, clipDuration, impactTime, arcRad, sweepSign,
                    isSecondaryHand: i > 0, handSignFlip: i > 0 ? -1f : 1f, timePhaseShift: phaseShift,
                    lowerLagSec: 0.026f * baseDuration, handLagSec: 0.044f * baseDuration);
            }
        }
        else
        {
            foreach (var handSide in hands)
            {
                AddSideSweepArmChain(clip, handSide, baseDuration, clipDuration, impactTime, arcRad, sweepSign,
                    isSecondaryHand: false, handSignFlip: 1f, timePhaseShift: 0f,
                    lowerLagSec: 0.026f * baseDuration, handLagSec: 0.044f * baseDuration);
            }
        }

        TryAddFreeArmSideSweepCounterpose(clip, ctx, baseDuration, clipDuration, impactTime, arcRad, sweepSign);

        clip.AddEvent(new AnimationEvent { EventId = SwingStart, TimeSeconds = 0f });
        clip.AddEvent(new AnimationEvent { EventId = Impact, TimeSeconds = impactTime });
        clip.AddEvent(new AnimationEvent { EventId = SwingEnd, TimeSeconds = clipDuration });

        return clip;
    }

    /// <summary>
    /// +1 when primary weapon is on an odd side index (e.g. right on biped), -1 for even; drives wind-up vs sweep direction.
    /// </summary>
    private static float GetPrimaryWeaponSweepSign(CreatureAnimationContext ctx)
    {
        var hands = ctx.ParticipatingHandSideIndexes;
        if (hands.Count == 0)
            return 1f;
        return (hands[0] % 2 == 0) ? -1f : 1f;
    }

    private static void AddTorsoSideSweepTrack(AnimationClip clip, float T, float impactTime, float sweepSign)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Torso, SideIndex = side };

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Torso,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float d6 = 6f * (MathF.PI / 180f);
        float d10 = 10f * (MathF.PI / 180f);
        float d14 = 14f * (MathF.PI / 180f);

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(T * 0.10f, sweepSign * -d10 * 0.55f, sweepSign * -0.020f, -0.016f, 0f, sweepSign * -d6 * 0.42f, sweepSign * -d10 * 0.48f);
        K(T * 0.28f, sweepSign * -d14 * 0.88f, sweepSign * -0.032f, -0.022f, 0f, sweepSign * -d6 * 0.58f, sweepSign * -d14 * 0.82f);
        K(T * 0.38f, sweepSign * -d14 * 1.0f, sweepSign * -0.028f, -0.018f, 0f, sweepSign * -d6 * 0.52f, sweepSign * -d14 * 0.78f);
        K(T * 0.44f, sweepSign * -d10 * 0.42f, sweepSign * -0.012f, -0.010f, 0f, sweepSign * -d6 * 0.28f, sweepSign * -d10 * 0.32f);
        K(T * 0.48f, sweepSign * -d6 * 0.18f, sweepSign * -0.004f, -0.004f, 0f, sweepSign * -d6 * 0.12f, sweepSign * -d6 * 0.15f);
        K(impactTime, sweepSign * d14 * 0.78f, sweepSign * 0.036f, 0.012f, 0f, sweepSign * d6 * 0.48f, sweepSign * d10 * 0.38f);
        K(T * 0.66f, sweepSign * d10 * 0.52f, sweepSign * 0.028f, 0.010f, 0f, sweepSign * d6 * 0.32f, sweepSign * d10 * 0.22f);
        K(T * 0.86f, sweepSign * d6 * 0.18f, sweepSign * 0.010f, 0f, 0f, sweepSign * d6 * 0.10f, sweepSign * d6 * 0.12f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddHeadSideSweepTrack(AnimationClip clip, float T, float impactTime, float sweepSign)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Head, SideIndex = side };
        const float f = 0.48f;
        float lag = T * 0.035f;

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Head,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float d5 = 5f * (MathF.PI / 180f) * f;
        float d9 = 9f * (MathF.PI / 180f) * f;

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(T * 0.12f + lag, sweepSign * -d9 * 0.45f, sweepSign * -0.012f * f, -0.010f * f, 0f, sweepSign * -d5 * 0.35f, sweepSign * -d9 * 0.4f);
        K(T * 0.32f + lag, sweepSign * -d9 * 0.82f, sweepSign * -0.020f * f, -0.014f * f, 0f, sweepSign * -d5 * 0.48f, sweepSign * -d9 * 0.72f);
        K(T * 0.46f + lag, sweepSign * -d9 * 0.55f, sweepSign * -0.010f * f, -0.008f * f, 0f, sweepSign * -d5 * 0.28f, sweepSign * -d9 * 0.35f);
        K(impactTime + lag * 0.45f, sweepSign * d9 * 0.62f, sweepSign * 0.018f * f, 0.008f * f, 0f, sweepSign * d5 * 0.38f, sweepSign * d9 * 0.28f);
        K(T * 0.74f, sweepSign * d5 * 0.22f, sweepSign * 0.008f * f, 0f, 0f, sweepSign * d5 * 0.12f, sweepSign * d5 * 0.1f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddSideSweepArmChain(
        AnimationClip clip, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float arcRad, float sweepSign, bool isSecondaryHand, float handSignFlip,
        float timePhaseShift, float lowerLagSec, float handLagSec)
    {
        float halfArcMag = arcRad * 0.52f * handSignFlip;
        float T = clipDuration;

        AddSideSweepPartTrack(clip, BodyPartType.UpperArm, sideIndex, baseDuration, T, impactTime, halfArcMag, sweepSign,
            timePhaseShift, lagSec: 0f, isSecondaryHand);
        AddSideSweepPartTrack(clip, BodyPartType.LowerArm, sideIndex, baseDuration, T, impactTime, halfArcMag * 0.64f, sweepSign,
            timePhaseShift, lagSec: lowerLagSec, isSecondaryHand);
        AddSideSweepPartTrack(clip, BodyPartType.Hand, sideIndex, baseDuration, T, impactTime, halfArcMag * 0.40f, sweepSign,
            timePhaseShift, lagSec: handLagSec, isSecondaryHand);
        AddSideSweepFingerTrack(clip, sideIndex, baseDuration, T, impactTime, timePhaseShift);
    }

    private static void AddSideSweepPartTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float halfArcMag, float sweepSign, float timePhaseShift, float lagSec, bool isSecondaryHand)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift + lagSec, T);

        float secondaryTwist = isSecondaryHand ? sweepSign * -0.11f * Math.Abs(halfArcMag) : 0f;

        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        void Kf(float time, float rot, float ox, float oy, float pitch)
        {
            float clamped = Math.Clamp(time, 0f, T);
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = clamped,
                PlaneRotationRadians = rot + secondaryTwist,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch
            });
        }

        float mag = Math.Abs(halfArcMag);

        Kf(t(0f), 0f, 0f, 0f, 0f);
        Kf(t(0.07f), sweepSign * (-mag * 0.28f), sweepSign * (-0.14f * mag), -0.006f, MathF.PI / 16f);
        Kf(t(0.24f), sweepSign * (-mag * 0.72f), sweepSign * (-0.26f * mag), -0.012f, MathF.PI / 11f);
        Kf(t(0.36f), sweepSign * (-mag * 0.95f), sweepSign * (-0.30f * mag), -0.010f, MathF.PI / 9.5f);
        Kf(t(0.42f), sweepSign * (-mag * 0.62f), sweepSign * (-0.18f * mag), -0.006f, MathF.PI / 11f);
        Kf(t(0.47f), sweepSign * (mag * 0.12f), sweepSign * (0.10f * mag), -0.002f, MathF.PI / 13f);
        float strikeT = Math.Min(Math.Max(impactTime + timePhaseShift * 0.025f, t(0.47f)), T);
        Kf(strikeT, sweepSign * (mag * 0.96f), sweepSign * (0.24f * mag), 0.006f, MathF.PI / 10f);
        Kf(t(0.70f), sweepSign * (mag * 0.48f), sweepSign * (0.16f * mag), 0.010f, MathF.PI / 12f);
        Kf(t(0.86f), sweepSign * (mag * 0.12f), sweepSign * (0.04f * mag), 0.004f, MathF.PI / 16f);
        Kf(T, sweepSign * (mag * 0.03f), 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddSideSweepFingerTrack(
        AnimationClip clip, int sideIndex, float baseDuration, float clipDuration, float impactTime, float timePhaseShift)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift, T);

        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = sideIndex };

        float tWind = t(0.32f);
        float tImpactKey = Math.Min(Math.Max(impactTime + timePhaseShift * 0.14f, tWind + 1e-4f), T);

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = t(0f), PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tWind, PlaneRotationRadians = 0.32f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tImpactKey,
            PlaneRotationRadians = -0.11f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = T, PlaneRotationRadians = 0f
        });

        clip.AddTrack(track);
    }

    private static void TryAddFreeArmSideSweepCounterpose(
        AnimationClip clip, CreatureAnimationContext ctx,
        float baseDuration, float clipDuration, float impactTime, float arcRad, float sweepSign)
    {
        var freeSideNullable = TryGetFreeArmSide(ctx);
        if (!freeSideNullable.HasValue)
            return;

        int freeSide = freeSideNullable.Value;
        float mag = arcRad * 0.30f;
        float oppose = -sweepSign * (freeSide % 2 == 0 ? 1f : -1f);

        float t0 = 0f;
        float tGuard = baseDuration * 0.18f;
        float tWide = baseDuration * 0.34f;
        float tStrike = impactTime;
        float tFollow = baseDuration * 0.70f;
        float tEnd = clipDuration;

        float peakRot = mag * oppose;

        AddSimpleArmCounterTrack(clip, BodyPartType.UpperArm, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.04f, tStrike, tFollow, tEnd,
            peakRot * 1.1f);
        AddSimpleArmCounterTrack(clip, BodyPartType.LowerArm, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.04f, tStrike, tFollow, tEnd,
            peakRot * 0.65f);
        AddSimpleArmCounterTrack(clip, BodyPartType.Hand, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.04f, tStrike, tFollow, tEnd,
            peakRot * 0.42f);

        AddFingerCounterTrack(clip, freeSide, t0, tWide, tStrike, tEnd);
    }

    private static AnimationClip BuildForwardOverheadCleaveClip(CreatureAnimationContext ctx, SwingProfile profile)
    {
        float baseDuration = profile.Duration * ForwardDurationMultiplier;
        var hands = ctx.ParticipatingHandSideIndexes;

        float clipDuration = baseDuration;
        if (ctx.Grip == GripStyle.DualWield && hands.Count > 1)
            clipDuration = baseDuration + (hands.Count - 1) * profile.Duration * 0.4f;

        float impactTime = baseDuration * ForwardImpactPhase;
        if (impactTime >= clipDuration)
            impactTime = clipDuration * 0.52f;

        var clip = new AnimationClip
        {
            ClipId = $"swing_{ctx.Grip}_forward",
            DurationSeconds = clipDuration,
            IsLooping = false
        };

        float arcRad = MathHelper.ToRadians(profile.ArcDeg) * 0.95f;

        AddTorsoForwardCleaveTrack(clip, clipDuration, impactTime);
        AddHeadForwardCleaveTrack(clip, clipDuration, impactTime);

        if (ctx.Grip == GripStyle.DualWield)
        {
            for (int i = 0; i < hands.Count; i++)
            {
                float phaseShift = i * profile.Duration * 0.4f;
                AddForwardCleaveArmChain(clip, hands[i], baseDuration, clipDuration, impactTime, arcRad,
                    isSecondaryHand: i > 0, signFlip: i > 0 ? -1f : 1f, timePhaseShift: phaseShift,
                    lowerLagSec: 0.028f * baseDuration, handLagSec: 0.048f * baseDuration);
            }
        }
        else
        {
            foreach (var handSide in hands)
            {
                AddForwardCleaveArmChain(clip, handSide, baseDuration, clipDuration, impactTime, arcRad,
                    isSecondaryHand: false, signFlip: 1f, timePhaseShift: 0f,
                    lowerLagSec: 0.028f * baseDuration, handLagSec: 0.048f * baseDuration);
            }
        }

        TryAddFreeArmForwardCounterpose(clip, ctx, baseDuration, clipDuration, impactTime, arcRad);

        clip.AddEvent(new AnimationEvent { EventId = SwingStart, TimeSeconds = 0f });
        clip.AddEvent(new AnimationEvent { EventId = Impact, TimeSeconds = impactTime });
        clip.AddEvent(new AnimationEvent { EventId = SwingEnd, TimeSeconds = clipDuration });

        return clip;
    }

    /// <summary>First non-participating arm side for counterbalance, if any.</summary>
    private static int? TryGetFreeArmSide(CreatureAnimationContext ctx)
    {
        if (ctx.ArmCount <= 0)
            return null;

        var busy = new HashSet<int>(ctx.ParticipatingHandSideIndexes);
        for (int s = 0; s < ctx.ArmCount; s++)
        {
            if (!busy.Contains(s))
                return s;
        }

        return null;
    }

    private static void TryAddFreeArmForwardCounterpose(
        AnimationClip clip, CreatureAnimationContext ctx,
        float baseDuration, float clipDuration, float impactTime, float arcRad)
    {
        var freeSideNullable = TryGetFreeArmSide(ctx);
        if (!freeSideNullable.HasValue)
            return;

        int freeSide = freeSideNullable.Value;

        float halfArc = arcRad * 0.35f;
        float sign = freeSide % 2 == 0 ? 1f : -1f;

        float t0 = 0f;
        float tLean = baseDuration * 0.08f;
        float tCounter = baseDuration * 0.32f;
        float tOpen = baseDuration * 0.38f;
        float tStrike = impactTime;
        float tFollow = baseDuration * 0.72f;
        float tEnd = clipDuration;

        AddSimpleArmCounterTrack(clip, BodyPartType.UpperArm, freeSide, t0, tLean, tCounter, tOpen, tStrike, tFollow, tEnd,
            halfArc * sign * 0.9f);
        AddSimpleArmCounterTrack(clip, BodyPartType.LowerArm, freeSide, t0, tLean, tCounter, tOpen, tStrike, tFollow, tEnd,
            halfArc * 0.55f * sign * 0.9f);
        AddSimpleArmCounterTrack(clip, BodyPartType.Hand, freeSide, t0, tLean, tCounter, tOpen, tStrike, tFollow, tEnd,
            halfArc * 0.35f * sign * 0.9f);

        AddFingerCounterTrack(clip, freeSide, t0, tCounter, tStrike, tEnd);
    }

    private static void AddSimpleArmCounterTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float t0, float tLean, float tCounter, float tOpen, float tStrike, float tFollow, float tEnd,
        float peakRot)
    {
        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        void K(float t, float rot, float ox, float oy, float pitch)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = Math.Clamp(t, 0f, tEnd),
                PlaneRotationRadians = rot,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch
            });
        }

        K(t0, 0f, 0f, 0f, 0f);
        K(tLean, peakRot * 0.15f, peakRot * 0.08f, -0.012f, MathF.PI / 28f);
        K(tCounter, peakRot * 0.85f, peakRot * 0.12f, -0.018f, MathF.PI / 22f);
        K(tOpen, peakRot * 0.95f, peakRot * 0.14f, -0.015f, MathF.PI / 26f);
        K(tStrike, peakRot * 0.25f, peakRot * 0.05f, 0f, MathF.PI / 36f);
        K(tFollow, peakRot * 0.12f, 0f, 0f, MathF.PI / 40f);
        K(tEnd, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddFingerCounterTrack(
        AnimationClip clip, int sideIndex,
        float t0, float tWind, float tStrike, float tEnd)
    {
        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = sideIndex };
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = t0, PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tWind, PlaneRotationRadians = 0.12f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tStrike, PlaneRotationRadians = -0.04f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tEnd, PlaneRotationRadians = 0f
        });
        clip.AddTrack(track);
    }

    private static void AddTorsoForwardCleaveTrack(AnimationClip clip, float T, float impactTime)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Torso, SideIndex = side };

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Torso,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float deg2 = 2f * (MathF.PI / 180f);
        float deg4 = 4f * (MathF.PI / 180f);
        float deg5 = 5f * (MathF.PI / 180f);

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(T * 0.08f, -deg2 * 0.35f, 0f, -0.022f, 0f, 0f, deg4 * 0.6f);
        K(T * 0.28f, -deg5 * 0.45f, 0.006f, -0.028f, 0f, deg2 * 0.5f, deg5 * 0.85f);
        K(T * 0.38f, -deg5 * 0.55f, 0.010f, -0.026f, 0f, deg2 * 0.65f, deg5 * 1.1f);
        K(T * 0.44f, -deg4 * 0.35f, 0.022f, -0.018f, 0f, deg2 * 0.4f, deg4 * 0.7f);
        K(T * 0.50f, deg2 * 0.25f, 0.028f, -0.008f, 0f, deg2 * 0.2f, deg4 * 0.35f);
        K(impactTime, deg4 * 0.55f, 0.032f, 0.018f, 0f, deg2 * 0.15f, deg2 * 0.25f);
        K(T * 0.72f, deg2 * 0.35f, 0.018f, 0.012f, 0f, deg2 * 0.08f, deg2 * 0.15f);
        K(T * 0.90f, deg2 * 0.12f, 0.006f, 0f, 0f, 0f, deg2 * 0.05f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddHeadForwardCleaveTrack(AnimationClip clip, float T, float impactTime)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Head, SideIndex = side };
        const float f = 0.42f;

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Head,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float lag = T * 0.03f;
        float d2 = 2f * (MathF.PI / 180f) * f;
        float d4 = 4f * (MathF.PI / 180f) * f;

        K(0f, 0f, 0f, 0f, 0f, 0f, 0f);
        K(T * 0.10f + lag, -d2 * 0.3f, 0f, -0.010f * f, 0f, 0f, d4 * 0.5f);
        K(T * 0.32f + lag, -d4 * 0.4f, 0.004f * f, -0.014f * f, 0f, d2 * 0.4f, d4 * 0.75f);
        K(T * 0.42f + lag, -d4 * 0.45f, 0.006f * f, -0.012f * f, 0f, d2 * 0.5f, d4 * 0.85f);
        K(T * 0.52f + lag, d2 * 0.35f, 0.012f * f, 0.006f * f, 0f, d2 * 0.12f, d2 * 0.2f);
        K(impactTime + lag * 0.5f, d4 * 0.45f, 0.014f * f, 0.008f * f, 0f, d2 * 0.1f, d2 * 0.15f);
        K(T * 0.78f, d2 * 0.2f, 0.005f * f, 0f, 0f, 0f, d2 * 0.06f);
        K(T, 0f, 0f, 0f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddForwardCleaveArmChain(
        AnimationClip clip, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float arcRad, bool isSecondaryHand, float signFlip,
        float timePhaseShift, float lowerLagSec, float handLagSec)
    {
        float halfArc = arcRad * 0.5f * signFlip;
        float T = clipDuration;

        AddForwardCleavePartTrack(clip, BodyPartType.UpperArm, sideIndex, baseDuration, T, impactTime, halfArc,
            timePhaseShift, lagSec: 0f, isSecondaryHand);
        AddForwardCleavePartTrack(clip, BodyPartType.LowerArm, sideIndex, baseDuration, T, impactTime, halfArc * 0.62f,
            timePhaseShift, lagSec: lowerLagSec, isSecondaryHand);
        AddForwardCleavePartTrack(clip, BodyPartType.Hand, sideIndex, baseDuration, T, impactTime, halfArc * 0.38f,
            timePhaseShift, lagSec: handLagSec, isSecondaryHand);
        AddForwardCleaveFingerTrack(clip, sideIndex, baseDuration, T, impactTime, timePhaseShift);
    }

    private static void AddForwardCleavePartTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float halfArc, float timePhaseShift, float lagSec, bool isSecondaryHand)
    {
        float T = clipDuration;
        float imp = impactTime;

        float t(float u) => Math.Min(u * baseDuration + timePhaseShift + lagSec, T);

        float windPeak = t(0.36f);
        float weightShift = t(0.44f);
        float driveStart = t(0.48f);
        float followThrough = t(0.70f);
        float recovery = t(0.88f);

        float secondaryTwist = isSecondaryHand ? -0.12f * halfArc : 0f;

        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        void Kf(float time, float rot, float ox, float oy, float pitch)
        {
            float clamped = Math.Clamp(time, 0f, T);
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = clamped,
                PlaneRotationRadians = rot + secondaryTwist,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch
            });
        }

        float raise = Math.Abs(halfArc) * 0.62f;

        Kf(t(0f), 0f, 0f, 0f, 0f);
        Kf(t(0.07f), -halfArc * 0.12f, -halfArc * 0.06f, -raise * 0.35f, MathF.PI / 5.5f);
        Kf(windPeak, -halfArc * 0.42f, -halfArc * 0.14f, -raise * 1.05f, MathF.PI / 3.2f);
        Kf(weightShift, -halfArc * 0.28f, -halfArc * 0.08f, -raise * 0.85f, MathF.PI / 3.6f);
        Kf(driveStart, halfArc * 0.08f, halfArc * 0.05f, -raise * 0.35f, MathF.PI / 5f);
        Kf(imp, halfArc * 0.98f, halfArc * 0.10f, raise * 0.22f, MathF.PI / 6.5f);
        Kf(followThrough, halfArc * 0.52f, halfArc * 0.06f, raise * 0.45f, MathF.PI / 9f);
        Kf(recovery, halfArc * 0.14f, halfArc * 0.02f, raise * 0.08f, MathF.PI / 14f);
        Kf(T, halfArc * 0.04f, 0f, 0f, 0f);

        clip.AddTrack(track);
    }

    private static void AddForwardCleaveFingerTrack(
        AnimationClip clip, int sideIndex, float baseDuration, float clipDuration, float impactTime, float timePhaseShift)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift, T);

        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = sideIndex };

        float tWind = t(0.34f);
        float tImpactKey = Math.Min(Math.Max(impactTime + timePhaseShift * 0.15f, tWind + 1e-4f), T);

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = t(0f), PlaneRotationRadians = 0f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tWind, PlaneRotationRadians = 0.34f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = tImpactKey,
            PlaneRotationRadians = -0.12f
        });
        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Finger, SideIndex = sideIndex,
            TimeSeconds = T, PlaneRotationRadians = 0f
        });

        clip.AddTrack(track);
    }

    // ── Mining Angled Clip ──────────────────────────────────────────────────────────────────────
    // Arms raise from the upper-right (lateral lean, hand above shoulder), then both arms drive
    // the weapon forward into the wall at reach, follow-through, return to rest.
    // This is a diagonal strike: wind-up comes from the side, impact is directly forward.

    private static AnimationClip BuildMiningAngledClip(CreatureAnimationContext ctx, SwingProfile profile)
    {
        float baseDuration = profile.Duration * MiningAngledDurationMultiplier * MiningPresentationDurationScale;
        var hands = ctx.ParticipatingHandSideIndexes;

        float clipDuration = baseDuration;
        if (ctx.Grip == GripStyle.DualWield && hands.Count > 1)
            clipDuration = baseDuration + (hands.Count - 1) * profile.Duration * 0.38f;

        float impactTime = baseDuration * MiningAngledImpactPhase;
        if (impactTime >= clipDuration)
            impactTime = clipDuration * 0.55f;

        var clip = new AnimationClip
        {
            ClipId = $"swing_{ctx.Grip}_mining_angled",
            DurationSeconds = clipDuration,
            IsLooping = false
        };

        float arcRad = MathHelper.ToRadians(profile.ArcDeg) * 1.05f;
        float sweepSign = GetPrimaryWeaponSweepSign(ctx);

        AddTorsoMiningAngledTrack(clip, clipDuration, impactTime, sweepSign);
        AddHeadMiningAngledTrack(clip, clipDuration, impactTime, sweepSign);

        if (ctx.Grip == GripStyle.DualWield)
        {
            for (int i = 0; i < hands.Count; i++)
            {
                float phaseShift = i * profile.Duration * 0.38f;
                AddMiningAngledArmChain(clip, hands[i], baseDuration, clipDuration, impactTime, arcRad, sweepSign,
                    isSecondaryHand: i > 0, signFlip: i > 0 ? -1f : 1f, timePhaseShift: phaseShift,
                    lowerLagSec: 0.030f * baseDuration, handLagSec: 0.050f * baseDuration);
            }
        }
        else
        {
            foreach (var handSide in hands)
            {
                AddMiningAngledArmChain(clip, handSide, baseDuration, clipDuration, impactTime, arcRad, sweepSign,
                    isSecondaryHand: false, signFlip: 1f, timePhaseShift: 0f,
                    lowerLagSec: 0.030f * baseDuration, handLagSec: 0.050f * baseDuration);
            }
        }

        TryAddFreeArmMiningAngledCounterpose(clip, ctx, baseDuration, clipDuration, impactTime, arcRad, sweepSign);

        clip.AddEvent(new AnimationEvent { EventId = SwingStart, TimeSeconds = 0f });
        clip.AddEvent(new AnimationEvent { EventId = Impact, TimeSeconds = impactTime });
        clip.AddEvent(new AnimationEvent { EventId = SwingEnd, TimeSeconds = clipDuration });

        return clip;
    }

    private static void AddTorsoMiningAngledTrack(AnimationClip clip, float T, float impactTime, float sweepSign)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Torso, SideIndex = side };

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Torso,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        // Angled mining: torso leans toward the swing side during wind-up, then pushes forward at impact.
        float d4 = 4f * (MathF.PI / 180f);
        float d6 = 6f * (MathF.PI / 180f);
        float d8 = 8f * (MathF.PI / 180f);

        K(0f,          0f,                   0f,   0f,    0f, 0f,                     0f);
        K(T * 0.08f,   sweepSign * -d4*0.4f, 0f,  -0.018f, 0f, sweepSign * -d4*0.3f,   sweepSign * -d6*0.5f);
        K(T * 0.28f,   sweepSign * -d8*0.7f, sweepSign * -0.020f, -0.026f, 0f, sweepSign * -d4*0.5f, sweepSign * -d8*0.8f);
        K(T * 0.42f,   sweepSign * -d6*0.5f, sweepSign * -0.010f, -0.020f, 0f, sweepSign * -d4*0.3f, sweepSign * -d6*0.55f);
        K(T * 0.50f,   0f,                   0.014f, -0.008f, 0f, 0f,                  d4*0.2f);
        K(impactTime,  d4*0.45f,             0.026f,  0.016f, 0f, d4*0.12f,             d4*0.18f);
        K(T * 0.72f,   d4*0.22f,             0.012f,  0.008f, 0f, 0f,                   d4*0.08f);
        K(T * 0.90f,   d4*0.06f,             0.004f,  0f,    0f, 0f,                     0f);
        K(T,           0f,                   0f,      0f,    0f, 0f,                     0f);

        clip.AddTrack(track);
    }

    private static void AddHeadMiningAngledTrack(AnimationClip clip, float T, float impactTime, float sweepSign)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Head, SideIndex = side };
        const float f = 0.44f;
        float lag = T * 0.032f;

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Head,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float d5 = 5f * (MathF.PI / 180f) * f;
        float d8 = 8f * (MathF.PI / 180f) * f;

        K(0f,                   0f,                          0f,              0f,              0f, 0f,                          0f);
        K(T*0.12f + lag,        sweepSign * -d8*0.45f,       sweepSign*-0.012f*f, -0.012f*f,  0f, sweepSign * -d5*0.35f,       sweepSign * -d8*0.42f);
        K(T*0.34f + lag,        sweepSign * -d8*0.62f,       sweepSign*-0.018f*f, -0.018f*f,  0f, sweepSign * -d5*0.48f,       sweepSign * -d8*0.60f);
        K(impactTime + lag*0.5f, d8*0.38f,                   0.012f*f,         0.010f*f,       0f, d5*0.25f,                    d5*0.22f);
        K(T*0.80f,              d5*0.14f,                    0.006f*f,         0f,             0f, 0f,                          d5*0.08f);
        K(T,                    0f,                          0f,               0f,             0f, 0f,                          0f);

        clip.AddTrack(track);
    }

    private static void AddMiningAngledArmChain(
        AnimationClip clip, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float arcRad, float sweepSign, bool isSecondaryHand, float signFlip,
        float timePhaseShift, float lowerLagSec, float handLagSec)
    {
        // halfArc: angled swing uses a slightly smaller arc than forward cleave —
        // the arms raise to the side then pivot forward, so the effective travel is 0.48 of full arc.
        float halfArc = arcRad * 0.48f * signFlip;
        float T = clipDuration;

        AddMiningAngledPartTrack(clip, BodyPartType.UpperArm, sideIndex, baseDuration, T, impactTime, halfArc, sweepSign,
            timePhaseShift, lagSec: 0f, isSecondaryHand);
        AddMiningAngledPartTrack(clip, BodyPartType.LowerArm, sideIndex, baseDuration, T, impactTime, halfArc * 0.60f, sweepSign,
            timePhaseShift, lagSec: lowerLagSec, isSecondaryHand);
        AddMiningAngledPartTrack(clip, BodyPartType.Hand, sideIndex, baseDuration, T, impactTime, halfArc * 0.36f, sweepSign,
            timePhaseShift, lagSec: handLagSec, isSecondaryHand);
        AddMiningAngledFingerTrack(clip, sideIndex, baseDuration, T, impactTime, timePhaseShift);
    }

    private static void AddMiningAngledPartTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float halfArc, float sweepSign, float timePhaseShift, float lagSec, bool isSecondaryHand)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift + lagSec, T);

        float secondaryTwist = isSecondaryHand ? sweepSign * -0.10f * Math.Abs(halfArc) : 0f;

        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        void Kf(float time, float rot, float ox, float oy, float pitch)
        {
            float clamped = Math.Clamp(time, 0f, T);
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = clamped,
                PlaneRotationRadians = rot + secondaryTwist,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch
            });
        }

        // Wind-up: arm raises to upper-right (lateral + upward displacement).
        // Strike: arm drives forward into wall (foreshortening peaks at impact).
        // Return: arm pulls back to rest.
        float mag = Math.Abs(halfArc);
        float raise = mag * 0.70f;

        Kf(t(0f),   0f,                          0f,                     0f,           0f);
        Kf(t(0.06f), sweepSign * (-mag*0.18f),   sweepSign*(-0.12f*mag), -raise*0.28f, MathF.PI/6f);
        Kf(t(0.26f), sweepSign * (-mag*0.55f),   sweepSign*(-0.22f*mag), -raise*0.90f, MathF.PI/3.8f);
        Kf(t(0.38f), sweepSign * (-mag*0.72f),   sweepSign*(-0.26f*mag), -raise*1.10f, MathF.PI/3.2f);
        Kf(t(0.46f), sweepSign * (-mag*0.35f),   sweepSign*(-0.10f*mag), -raise*0.55f, MathF.PI/4.5f);
        Kf(t(0.51f), halfArc   *   0.10f,        halfArc   *  0.05f,     -raise*0.10f, MathF.PI/5.5f);
        // Impact: weapon drives fully forward — prominent foreshortening.
        float strikeT = Math.Min(Math.Max(impactTime + timePhaseShift * 0.02f, t(0.51f)), T);
        Kf(strikeT,  halfArc   *   0.95f,        halfArc   *  0.11f,      raise*0.24f, MathF.PI/5f);
        Kf(t(0.72f), halfArc   *   0.48f,        halfArc   *  0.06f,      raise*0.40f, MathF.PI/8f);
        Kf(t(0.88f), halfArc   *   0.12f,        halfArc   *  0.02f,      raise*0.06f, MathF.PI/14f);
        Kf(T,        halfArc   *   0.03f,         0f,                     0f,           0f);

        clip.AddTrack(track);
    }

    private static void AddMiningAngledFingerTrack(
        AnimationClip clip, int sideIndex, float baseDuration, float clipDuration, float impactTime, float timePhaseShift)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift, T);

        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = sideIndex };

        float tWind = t(0.35f);
        float tImpactKey = Math.Min(Math.Max(impactTime + timePhaseShift * 0.14f, tWind + 1e-4f), T);

        track.AddKeyframe(new AnimationKeyframe { PartType = BodyPartType.Finger, SideIndex = sideIndex, TimeSeconds = t(0f), PlaneRotationRadians = 0f });
        track.AddKeyframe(new AnimationKeyframe { PartType = BodyPartType.Finger, SideIndex = sideIndex, TimeSeconds = tWind, PlaneRotationRadians = 0.36f });
        track.AddKeyframe(new AnimationKeyframe { PartType = BodyPartType.Finger, SideIndex = sideIndex, TimeSeconds = tImpactKey, PlaneRotationRadians = -0.13f });
        track.AddKeyframe(new AnimationKeyframe { PartType = BodyPartType.Finger, SideIndex = sideIndex, TimeSeconds = T, PlaneRotationRadians = 0f });

        clip.AddTrack(track);
    }

    private static void TryAddFreeArmMiningAngledCounterpose(
        AnimationClip clip, CreatureAnimationContext ctx,
        float baseDuration, float clipDuration, float impactTime, float arcRad, float sweepSign)
    {
        var freeSideNullable = TryGetFreeArmSide(ctx);
        if (!freeSideNullable.HasValue)
            return;

        int freeSide = freeSideNullable.Value;
        float mag = arcRad * 0.28f;
        float oppose = -sweepSign * (freeSide % 2 == 0 ? 1f : -1f);

        float t0 = 0f;
        float tGuard = baseDuration * 0.16f;
        float tWide = baseDuration * 0.36f;
        float tStrike = impactTime;
        float tFollow = baseDuration * 0.72f;
        float tEnd = clipDuration;

        float peakRot = mag * oppose;

        AddSimpleArmCounterTrack(clip, BodyPartType.UpperArm, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.04f, tStrike, tFollow, tEnd, peakRot * 1.05f);
        AddSimpleArmCounterTrack(clip, BodyPartType.LowerArm, freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.04f, tStrike, tFollow, tEnd, peakRot * 0.62f);
        AddSimpleArmCounterTrack(clip, BodyPartType.Hand,     freeSide, t0, tGuard, tWide, tWide + baseDuration * 0.04f, tStrike, tFollow, tEnd, peakRot * 0.40f);
        AddFingerCounterTrack(clip, freeSide, t0, tWide, tStrike, tEnd);
    }

    // ── Mining Overhead Clip ────────────────────────────────────────────────────────────────────
    // Arms lift symmetrically overhead (weapon raised high), then push straight out toward the wall.
    // At impact both arms are extended forward with strong foreshortening; returns to rest after.

    private static AnimationClip BuildMiningOverheadClip(CreatureAnimationContext ctx, SwingProfile profile)
    {
        float baseDuration = profile.Duration * MiningOverheadDurationMultiplier * MiningPresentationDurationScale;
        var hands = ctx.ParticipatingHandSideIndexes;

        float clipDuration = baseDuration;
        if (ctx.Grip == GripStyle.DualWield && hands.Count > 1)
            clipDuration = baseDuration + (hands.Count - 1) * profile.Duration * 0.36f;

        float impactTime = baseDuration * MiningOverheadImpactPhase;
        if (impactTime >= clipDuration)
            impactTime = clipDuration * 0.58f;

        var clip = new AnimationClip
        {
            ClipId = $"swing_{ctx.Grip}_mining_overhead",
            DurationSeconds = clipDuration,
            IsLooping = false
        };

        float arcRad = MathHelper.ToRadians(profile.ArcDeg) * 1.10f;

        AddTorsoMiningOverheadTrack(clip, clipDuration, impactTime);
        AddHeadMiningOverheadTrack(clip, clipDuration, impactTime);

        if (ctx.Grip == GripStyle.DualWield)
        {
            for (int i = 0; i < hands.Count; i++)
            {
                float phaseShift = i * profile.Duration * 0.36f;
                AddMiningOverheadArmChain(clip, hands[i], baseDuration, clipDuration, impactTime, arcRad,
                    isSecondaryHand: i > 0, signFlip: i > 0 ? -1f : 1f, timePhaseShift: phaseShift,
                    lowerLagSec: 0.025f * baseDuration, handLagSec: 0.042f * baseDuration);
            }
        }
        else
        {
            foreach (var handSide in hands)
            {
                AddMiningOverheadArmChain(clip, handSide, baseDuration, clipDuration, impactTime, arcRad,
                    isSecondaryHand: false, signFlip: 1f, timePhaseShift: 0f,
                    lowerLagSec: 0.025f * baseDuration, handLagSec: 0.042f * baseDuration);
            }
        }

        TryAddFreeArmMiningOverheadCounterpose(clip, ctx, baseDuration, clipDuration, impactTime, arcRad);

        clip.AddEvent(new AnimationEvent { EventId = SwingStart, TimeSeconds = 0f });
        clip.AddEvent(new AnimationEvent { EventId = Impact, TimeSeconds = impactTime });
        clip.AddEvent(new AnimationEvent { EventId = SwingEnd, TimeSeconds = clipDuration });

        return clip;
    }

    private static void AddTorsoMiningOverheadTrack(AnimationClip clip, float T, float impactTime)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Torso, SideIndex = side };

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Torso,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        // Overhead: torso arches back slightly during overhead raise, then leans forward at impact.
        float d3 = 3f * (MathF.PI / 180f);
        float d5 = 5f * (MathF.PI / 180f);
        float d7 = 7f * (MathF.PI / 180f);

        K(0f,          0f,       0f,    0f,    0f, 0f,    0f);
        K(T * 0.10f,  -d3*0.4f,  0f,  -0.014f, 0f, 0f,   d5*0.35f);
        K(T * 0.30f,  -d7*0.55f, 0.004f, -0.030f, 0f, d3*0.3f, d7*0.65f);
        K(T * 0.42f,  -d7*0.62f, 0.008f, -0.028f, 0f, d3*0.4f, d7*0.72f);
        K(T * 0.50f,  -d3*0.25f, 0.018f, -0.010f, 0f, d3*0.2f, d5*0.30f);
        K(impactTime,  d5*0.55f, 0.030f,  0.020f, 0f, d3*0.1f, d3*0.20f);
        K(T * 0.74f,   d3*0.28f, 0.016f,  0.010f, 0f, 0f,       d3*0.10f);
        K(T * 0.92f,   d3*0.08f, 0.004f,  0f,    0f, 0f,         0f);
        K(T,           0f,       0f,      0f,    0f, 0f,           0f);

        clip.AddTrack(track);
    }

    private static void AddHeadMiningOverheadTrack(AnimationClip clip, float T, float impactTime)
    {
        const int side = 0;
        var track = new AnimationTrack { PartType = BodyPartType.Head, SideIndex = side };
        const float f = 0.42f;
        float lag = T * 0.030f;

        void K(float t, float plane, float ox, float oy, float pitch, float yaw, float roll)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = BodyPartType.Head,
                SideIndex = side,
                TimeSeconds = Math.Clamp(t, 0f, T),
                PlaneRotationRadians = plane,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch,
                FacingTiltRadians = yaw,
                SideTiltRadians = roll
            });
        }

        float d4 = 4f * (MathF.PI / 180f) * f;
        float d6 = 6f * (MathF.PI / 180f) * f;

        K(0f,                    0f,        0f,           0f,           0f, 0f,      0f);
        K(T*0.12f + lag,        -d6*0.42f,  0f,          -0.012f*f,    0f, 0f,      d6*0.40f);
        K(T*0.36f + lag,        -d6*0.55f,  0.004f*f,   -0.016f*f,    0f, d4*0.35f, d6*0.52f);
        K(T*0.50f + lag,        -d4*0.22f,  0.010f*f,   -0.006f*f,    0f, d4*0.18f, d4*0.22f);
        K(impactTime + lag*0.5f, d6*0.48f,  0.014f*f,    0.010f*f,    0f, d4*0.12f, d4*0.18f);
        K(T*0.80f,               d4*0.16f,  0.006f*f,    0f,           0f, 0f,       d4*0.06f);
        K(T,                     0f,        0f,           0f,           0f, 0f,       0f);

        clip.AddTrack(track);
    }

    private static void AddMiningOverheadArmChain(
        AnimationClip clip, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float arcRad, bool isSecondaryHand, float signFlip,
        float timePhaseShift, float lowerLagSec, float handLagSec)
    {
        // Overhead swing: arms go straight up then punch forward — halfArc is full forward extent.
        float halfArc = arcRad * 0.52f * signFlip;
        float T = clipDuration;

        AddMiningOverheadPartTrack(clip, BodyPartType.UpperArm, sideIndex, baseDuration, T, impactTime, halfArc,
            timePhaseShift, lagSec: 0f, isSecondaryHand);
        AddMiningOverheadPartTrack(clip, BodyPartType.LowerArm, sideIndex, baseDuration, T, impactTime, halfArc * 0.64f,
            timePhaseShift, lagSec: lowerLagSec, isSecondaryHand);
        AddMiningOverheadPartTrack(clip, BodyPartType.Hand, sideIndex, baseDuration, T, impactTime, halfArc * 0.38f,
            timePhaseShift, lagSec: handLagSec, isSecondaryHand);
        AddMiningOverheadFingerTrack(clip, sideIndex, baseDuration, T, impactTime, timePhaseShift);
    }

    private static void AddMiningOverheadPartTrack(
        AnimationClip clip, BodyPartType partType, int sideIndex,
        float baseDuration, float clipDuration, float impactTime,
        float halfArc, float timePhaseShift, float lagSec, bool isSecondaryHand)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift + lagSec, T);

        float secondaryTwist = isSecondaryHand ? -0.08f * halfArc : 0f;

        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        void Kf(float time, float rot, float ox, float oy, float pitch)
        {
            float clamped = Math.Clamp(time, 0f, T);
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = clamped,
                PlaneRotationRadians = rot + secondaryTwist,
                OffsetX = ox,
                OffsetY = oy,
                ForeshorteningPitchRadians = pitch
            });
        }

        // Overhead: arms pull back and up (large negative OffsetY = arms raised high).
        // At impact: arms thrust forward, maximum foreshortening (weapon reaches the wall).
        float mag = Math.Abs(halfArc);
        float raise = mag * 0.85f;

        Kf(t(0f),    0f,                          0f,                    0f,            0f);
        Kf(t(0.05f), -halfArc * 0.10f,            -halfArc * 0.06f,     -raise*0.22f,   MathF.PI/7f);
        Kf(t(0.24f), -halfArc * 0.45f,            -halfArc * 0.15f,     -raise*0.88f,   MathF.PI/3.5f);
        Kf(t(0.36f), -halfArc * 0.58f,            -halfArc * 0.18f,     -raise*1.12f,   MathF.PI/3.0f);
        Kf(t(0.44f), -halfArc * 0.28f,            -halfArc * 0.07f,     -raise*0.55f,   MathF.PI/4.5f);
        Kf(t(0.50f),  halfArc * 0.08f,             halfArc * 0.04f,     -raise*0.08f,   MathF.PI/6f);
        // Impact: weapon punches straight forward into the wall — strongest foreshortening of all clips.
        float strikeT = Math.Min(Math.Max(impactTime + timePhaseShift * 0.02f, t(0.50f)), T);
        Kf(strikeT,   halfArc * 0.97f,             halfArc * 0.10f,      raise*0.28f,   MathF.PI/4.2f);
        Kf(t(0.74f),  halfArc * 0.50f,             halfArc * 0.06f,      raise*0.44f,   MathF.PI/7f);
        Kf(t(0.90f),  halfArc * 0.12f,             halfArc * 0.02f,      raise*0.06f,   MathF.PI/13f);
        Kf(T,         halfArc * 0.03f,              0f,                   0f,            0f);

        clip.AddTrack(track);
    }

    private static void AddMiningOverheadFingerTrack(
        AnimationClip clip, int sideIndex, float baseDuration, float clipDuration, float impactTime, float timePhaseShift)
    {
        float T = clipDuration;
        float t(float u) => Math.Min(u * baseDuration + timePhaseShift, T);

        var track = new AnimationTrack { PartType = BodyPartType.Finger, SideIndex = sideIndex };

        float tWind = t(0.33f);
        float tImpactKey = Math.Min(Math.Max(impactTime + timePhaseShift * 0.14f, tWind + 1e-4f), T);

        track.AddKeyframe(new AnimationKeyframe { PartType = BodyPartType.Finger, SideIndex = sideIndex, TimeSeconds = t(0f), PlaneRotationRadians = 0f });
        track.AddKeyframe(new AnimationKeyframe { PartType = BodyPartType.Finger, SideIndex = sideIndex, TimeSeconds = tWind, PlaneRotationRadians = 0.38f });
        track.AddKeyframe(new AnimationKeyframe { PartType = BodyPartType.Finger, SideIndex = sideIndex, TimeSeconds = tImpactKey, PlaneRotationRadians = -0.14f });
        track.AddKeyframe(new AnimationKeyframe { PartType = BodyPartType.Finger, SideIndex = sideIndex, TimeSeconds = T, PlaneRotationRadians = 0f });

        clip.AddTrack(track);
    }

    private static void TryAddFreeArmMiningOverheadCounterpose(
        AnimationClip clip, CreatureAnimationContext ctx,
        float baseDuration, float clipDuration, float impactTime, float arcRad)
    {
        // Overhead swing: free arm helps stabilise, pulls back slightly then releases forward with weapon.
        var freeSideNullable = TryGetFreeArmSide(ctx);
        if (!freeSideNullable.HasValue)
            return;

        int freeSide = freeSideNullable.Value;
        float mag = arcRad * 0.22f;
        float sign = freeSide % 2 == 0 ? 1f : -1f;

        float t0 = 0f;
        float tLean = baseDuration * 0.10f;
        float tCounter = baseDuration * 0.34f;
        float tOpen = baseDuration * 0.42f;
        float tStrike = impactTime;
        float tFollow = baseDuration * 0.74f;
        float tEnd = clipDuration;

        float peakRot = mag * sign;

        AddSimpleArmCounterTrack(clip, BodyPartType.UpperArm, freeSide, t0, tLean, tCounter, tOpen, tStrike, tFollow, tEnd, peakRot * 0.85f);
        AddSimpleArmCounterTrack(clip, BodyPartType.LowerArm, freeSide, t0, tLean, tCounter, tOpen, tStrike, tFollow, tEnd, peakRot * 0.52f);
        AddSimpleArmCounterTrack(clip, BodyPartType.Hand,     freeSide, t0, tLean, tCounter, tOpen, tStrike, tFollow, tEnd, peakRot * 0.34f);
        AddFingerCounterTrack(clip, freeSide, t0, tCounter, tStrike, tEnd);
    }

    /// <summary>
    /// Short blend from an interrupted mining strike pose back to neutral upper-body rest.
    /// </summary>
    public AnimationClip BuildMiningInterruptRecoverClip(AnimationPose startPose, float durationSeconds = 0.28f)
    {
        durationSeconds = MathF.Max(0.12f, durationSeconds);
        var clip = new AnimationClip
        {
            ClipId = "mining_interrupt_recover",
            DurationSeconds = durationSeconds,
            IsLooping = false
        };

        foreach (var kvp in startPose.AllPoses)
        {
            var (partType, sideIndex) = kvp.Key;
            if (partType is BodyPartType.UpperLeg or BodyPartType.LowerLeg or BodyPartType.Foot or BodyPartType.Toe)
                continue;

            var p = kvp.Value;
            var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = 0f,
                PlaneRotationRadians = p.RotationRadians,
                OffsetX = p.OffsetX,
                OffsetY = p.OffsetY,
                ForeshorteningPitchRadians = p.PitchRadians,
                FacingTiltRadians = p.YawRadians,
                SideTiltRadians = p.RollRadians
            });

            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = durationSeconds,
                PlaneRotationRadians = 0f,
                OffsetX = 0f,
                OffsetY = 0f,
                ForeshorteningPitchRadians = 0f,
                FacingTiltRadians = 0f,
                SideTiltRadians = 0f
            });

            clip.AddTrack(track);
        }

        return clip;
    }

    private static class MathHelper
    {
        public static float ToRadians(float degrees) => degrees * MathF.PI / 180f;
    }
}
