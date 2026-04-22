namespace RandomDungeonFighter.CoreGameEngine.Models;

/// <summary>
/// Configuration for corpse decay behaviour.
/// </summary>
public sealed class CorpseSettings
{
    /// <summary>Whether corpses can rot at all. When false, corpses stay fresh indefinitely.</summary>
    public bool CanCorpsesRot { get; set; }

    /// <summary>Game-days from death until the corpse enters the Rotten stage.</summary>
    public double FreshToRottenGameDays { get; set; } = 3.0;

    /// <summary>Game-days from Rotten until the corpse becomes a Skeleton.</summary>
    public double RottenToSkeletonGameDays { get; set; } = 60.0;

    /// <summary>Future flag: whether temperature and biome affect decay speed.</summary>
    public bool EnvironmentAffectsDecay { get; set; }
}
