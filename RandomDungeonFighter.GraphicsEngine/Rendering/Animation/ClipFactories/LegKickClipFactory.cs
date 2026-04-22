using System;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

/// <summary>
/// Builds a short additive leg-kick clip for one side. Peak pose matches the design spec
/// (thigh and shin extension pitch, extra foot pitch, outward assembly yaw on the thigh);
/// start and end are neutral so the kick blends away cleanly onto walk or idle.
/// </summary>
public sealed class LegKickClipFactory
{
    /// <summary>Thigh and shin share this forward extension pitch (radians).</summary>
    public const float ExtensionPitchRad = 70f * (MathF.PI / 180f);

    /// <summary>Additional pitch on the foot relative to the shin (radians).</summary>
    public const float FootExtraPitchRad = 10f * (MathF.PI / 180f);

    /// <summary>Outward assembly rotation on the upper leg only (radians).</summary>
    public const float AssemblyPlaneRad = 15f * (MathF.PI / 180f);

    public const float DurationSeconds = 0.52f;

    private static readonly float[] Times =
    [
        0f,
        0.14f,
        0.24f,
        0.32f,
        DurationSeconds
    ];

    /// <summary>
    /// Creates a non-looping kick clip for <paramref name="kickLegSideIndex"/> (0 = left, 1 = right on a biped).
    /// </summary>
    public AnimationClip Create(CreatureAnimationContext ctx, int kickLegSideIndex)
    {
        if (kickLegSideIndex < 0 || kickLegSideIndex >= ctx.LegCount)
            throw new ArgumentOutOfRangeException(nameof(kickLegSideIndex));

        // Right leg: assembly rotates toward screen-left (negative plane rotation in our convention).
        float assemblySign = kickLegSideIndex == 1 ? -1f : 1f;
        float peakPlane = assemblySign * AssemblyPlaneRad;

        string id = kickLegSideIndex == 1 ? "leg_kick_right" : "leg_kick_left";

        var clip = new AnimationClip
        {
            ClipId = id,
            DurationSeconds = DurationSeconds,
            IsLooping = false
        };

        AddLegPitchTrack(clip, BodyPartType.UpperLeg, kickLegSideIndex, ExtensionPitchRad, peakPlane);
        AddLegPitchTrack(clip, BodyPartType.LowerLeg, kickLegSideIndex, ExtensionPitchRad, planePeak: 0f);
        AddLegPitchTrack(clip, BodyPartType.Foot, kickLegSideIndex, ExtensionPitchRad + FootExtraPitchRad, planePeak: 0f);

        return clip;
    }

    private static void AddLegPitchTrack(
        AnimationClip clip,
        BodyPartType partType,
        int sideIndex,
        float pitchPeak,
        float planePeak)
    {
        var track = new AnimationTrack { PartType = partType, SideIndex = sideIndex };

        // Ease in / hold / ease out — all channels return to zero for additive blending.
        float[] planeKeys = [0f, peakEase(planePeak, 0.55f), planePeak, planePeak, 0f];
        float[] pitchKeys = [0f, peakEase(pitchPeak, 0.55f), pitchPeak, pitchPeak, 0f];

        for (int i = 0; i < Times.Length; i++)
        {
            track.AddKeyframe(new AnimationKeyframe
            {
                PartType = partType,
                SideIndex = sideIndex,
                TimeSeconds = Times[i],
                PlaneRotationRadians = planeKeys[i],
                ForeshorteningPitchRadians = pitchKeys[i]
            });
        }

        clip.AddTrack(track);
    }

    /// <summary>Intermediate keyframe magnitude between rest and peak (smooth approach).</summary>
    private static float peakEase(float peak, float fraction)
    {
        return peak * fraction;
    }
}
