using System;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

/// <summary>
/// Head survey: turn left 70°, return to centre, turn right 70°, return to centre.
/// Drives <see cref="AnimationKeyframe.PlaneRotationRadians"/> on the head (same path as the limb inspector
/// arrow keys) so the head texture and all child parts (ears, nose, brain, etc.) inherit rotation from the joint hierarchy.
/// </summary>
public sealed class SurveyDungeonClipFactory : IAnimationClipFactory
{
    private const float TurnDegrees = 70f;
    private const float SegmentSeconds = 0.28f;

    public AnimationClip Create(CreatureAnimationContext ctx)
    {
        float turnRad = TurnDegrees * (MathF.PI / 180f);
        float duration = SegmentSeconds * 4f;

        var clip = new AnimationClip
        {
            ClipId = "survey_dungeon",
            DurationSeconds = duration,
            IsLooping = false
        };

        if (ctx.HeadCount <= 0)
            return clip;

        for (int h = 0; h < ctx.HeadCount; h++)
            AddHeadSurveyTrack(clip, h, turnRad, SegmentSeconds, duration);

        return clip;
    }

    private static void AddHeadSurveyTrack(AnimationClip clip, int headIndex, float turnRad, float segment, float duration)
    {
        var track = new AnimationTrack { PartType = BodyPartType.Head, SideIndex = headIndex };

        float t0 = 0f;
        float t1 = segment;
        float t2 = segment * 2f;
        float t3 = segment * 3f;
        float t4 = duration;

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Head,
            SideIndex = headIndex,
            TimeSeconds = t0,
            PlaneRotationRadians = 0f
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Head,
            SideIndex = headIndex,
            TimeSeconds = t1,
            PlaneRotationRadians = -turnRad
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Head,
            SideIndex = headIndex,
            TimeSeconds = t2,
            PlaneRotationRadians = 0f
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Head,
            SideIndex = headIndex,
            TimeSeconds = t3,
            PlaneRotationRadians = turnRad
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Head,
            SideIndex = headIndex,
            TimeSeconds = t4,
            PlaneRotationRadians = 0f
        });

        clip.AddTrack(track);
    }
}
