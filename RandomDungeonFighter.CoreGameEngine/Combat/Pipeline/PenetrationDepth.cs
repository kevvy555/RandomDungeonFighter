namespace RandomDungeonFighter.CoreGameEngine.Combat.Pipeline;

/// <summary>
/// How deeply a wound penetrated through tissue layers.
/// Determines whether organs behind the body part can be reached.
/// </summary>
public enum PenetrationDepth
{
    /// <summary>No penetration (zero damage or fully absorbed).</summary>
    None = 0,

    /// <summary>Surface wound only (skin layer). No organ risk.</summary>
    Surface = 1,

    /// <summary>Flesh-depth wound. Minor organ risk.</summary>
    Flesh = 2,

    /// <summary>Bone-depth wound. Moderate organ risk, fracture possible.</summary>
    Bone = 3,

    /// <summary>Full penetration through tissue — organs are reachable.</summary>
    OrganReach = 4
}
