using System;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Animation.Clips;

/// <summary>
/// Double head nod: tilt forward twice via <see cref="AnimationKeyframe.ForeshorteningPitchRadians"/>,
/// then return to neutral. Uses the same head pitch path as idle breathing and joint limits so the
/// head texture and child features follow
/// the presentation joint hierarchy.
/// </summary>
public sealed class NodDungeonClipFactory : IAnimationClipFactory
{
    private const float NodForwardDegrees = 28f;
    private const float SegmentSeconds = 0.22f;
    public const float DurationSeconds = SegmentSeconds * 4f;

    public AnimationClip Create(PortableCreatureAnimationContext ctx)
    {
        float nodRad = NodForwardDegrees * (MathF.PI / 180f);
        float duration = DurationSeconds;

        var clip = new AnimationClip
        {
            ClipId = "nod_dungeon",
            DurationSeconds = duration,
            IsLooping = false
        };

        if (ctx.HeadCount <= 0)
            return clip;

        for (int h = 0; h < ctx.HeadCount; h++)
            AddHeadNodTrack(clip, h, nodRad, SegmentSeconds, duration);

        return clip;
    }

    private static void AddHeadNodTrack(AnimationClip clip, int headIndex, float nodRad, float segment, float duration)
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
            PlaneRotationRadians = 0f,
            ForeshorteningPitchRadians = 0f
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Head,
            SideIndex = headIndex,
            TimeSeconds = t1,
            PlaneRotationRadians = 0f,
            ForeshorteningPitchRadians = nodRad
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Head,
            SideIndex = headIndex,
            TimeSeconds = t2,
            PlaneRotationRadians = 0f,
            ForeshorteningPitchRadians = 0f
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Head,
            SideIndex = headIndex,
            TimeSeconds = t3,
            PlaneRotationRadians = 0f,
            ForeshorteningPitchRadians = nodRad
        });

        track.AddKeyframe(new AnimationKeyframe
        {
            PartType = BodyPartType.Head,
            SideIndex = headIndex,
            TimeSeconds = t4,
            PlaneRotationRadians = 0f,
            ForeshorteningPitchRadians = 0f
        });

        clip.AddTrack(track);
    }
}
