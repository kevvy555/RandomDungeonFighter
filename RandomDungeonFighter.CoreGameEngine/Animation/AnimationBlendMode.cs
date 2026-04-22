namespace RandomDungeonFighter.CoreGameEngine.Animation;

/// <summary>
/// Defines how animation layers should be combined.
/// </summary>
public enum AnimationBlendMode
{
    /// <summary>
    /// Replace mode: higher-priority layers completely override lower-priority layers for affected parts.
    /// </summary>
    Replace,

    /// <summary>
    /// Additive mode: higher-priority layers add their rotation/offset to lower-priority layers.
    /// Useful for procedural effects like breathing, looking around, or recoil.
    /// </summary>
    Additive
}
