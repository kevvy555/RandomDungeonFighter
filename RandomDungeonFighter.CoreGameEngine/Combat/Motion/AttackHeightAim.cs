namespace RandomDungeonFighter.CoreGameEngine.Combat.Motion;

/// <summary>
/// Vertical aim for melee (-1 low, 0 mid, +1 high). Used by <see cref="Height.AttackVerticalRangeCalculator"/>.
/// </summary>
public readonly record struct AttackHeightAim(float VerticalAimNormalized)
{
    public static AttackHeightAim Neutral => new(0f);
}
