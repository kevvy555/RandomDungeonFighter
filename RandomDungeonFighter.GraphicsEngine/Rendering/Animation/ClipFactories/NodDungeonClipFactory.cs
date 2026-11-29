using RandomDungeonFighter.CoreGameEngine.Animation;
using Shared = RandomDungeonFighter.CoreGameEngine.Animation.Clips.NodDungeonClipFactory;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

/// <summary>Legacy adapter; timing and keyframes are shared with Godot.</summary>
public sealed class NodDungeonClipFactory : IAnimationClipFactory
{
    private readonly Shared _shared = new();
    public AnimationClip Create(CreatureAnimationContext context)
        => _shared.Create(context.ToPortable());
}
