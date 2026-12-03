namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Identifies the anatomical body plan of a creature, which determines
/// which foreshortening strategies and layout rules apply.
/// </summary>
public enum BodyPlan
{
    /// <summary>Bipedal humanoid: two arms, two legs, upright torso, head on top.</summary>
    Humanoid = 0,

    /// <summary>Four-legged creature (dog, horse, etc.). Future.</summary>
    Quadruped = 1,

    /// <summary>Eight-legged arachnid body plan. Future.</summary>
    Spider = 2,

    /// <summary>Limbless continuous-spine POC; not a campaign species.</summary>
    Serpentine = 3
}
