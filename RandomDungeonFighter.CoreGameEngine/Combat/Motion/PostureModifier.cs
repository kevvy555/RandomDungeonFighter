namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>
/// Vertical posture for jump/duck simulation during an attack phase (metres and scale).
/// </summary>
public readonly record struct PostureModifier(float HeightLiftMetres, float HeightScale)
{
    public static PostureModifier Neutral => new(0f, 1f);
}
