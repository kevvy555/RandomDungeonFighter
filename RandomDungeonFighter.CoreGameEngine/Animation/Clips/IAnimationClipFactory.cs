using RandomDungeonFighter.CoreGameEngine.Animation;

namespace RandomDungeonFighter.CoreGameEngine.Animation.Clips;

/// <summary>
/// Creates a reusable <see cref="AnimationClip"/> for a specific animation type
/// (walk, idle, swing, etc.). Implementations use <see cref="PortableCreatureAnimationContext"/>
/// to generate species-appropriate keyframes.
/// </summary>
public interface IAnimationClipFactory
{
    /// <summary>
    /// Creates an animation clip adapted to the given creature context.
    /// </summary>
    /// <param name="context">Summary of the creature's body layout and grip state.</param>
    /// <returns>A new animation clip ready for playback.</returns>
    AnimationClip Create(PortableCreatureAnimationContext context);
}
