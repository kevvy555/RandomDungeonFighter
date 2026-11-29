using RandomDungeonFighter.CoreGameEngine.Animation;
using Shared = RandomDungeonFighter.CoreGameEngine.Animation.Clips.LegKickClipFactory;

namespace RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;

/// <summary>Legacy adapter; timing and keyframes are shared with Godot.</summary>
public sealed class LegKickClipFactory
{
    public const float ExtensionPitchRad = Shared.ExtensionPitchRad;
    public const float FootExtraPitchRad = Shared.FootExtraPitchRad;
    public const float AssemblyPlaneRad = Shared.AssemblyPlaneRad;
    public const float DurationSeconds = Shared.DurationSeconds;
    private readonly Shared _shared = new();
    public AnimationClip Create(CreatureAnimationContext context, int kickLegSideIndex)
        => _shared.Create(context.ToPortable(), kickLegSideIndex);
}
