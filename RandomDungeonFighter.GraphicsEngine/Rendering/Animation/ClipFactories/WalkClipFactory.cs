using RandomDungeonFighter.CoreGameEngine.Animation;
using Shared = RandomDungeonFighter.CoreGameEngine.Animation.Clips.WalkClipFactory;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

/// <summary>Legacy adapter; timing and keyframes are shared with Godot.</summary>
public sealed class WalkClipFactory : IAnimationClipFactory
{
    public const float StepDuration = Shared.StepDuration;
    public const float FullCycleDuration = Shared.FullCycleDuration;
    private readonly Shared _shared = new();
    public AnimationClip Create(CreatureAnimationContext context)
        => _shared.Create(context.ToPortable());
}
