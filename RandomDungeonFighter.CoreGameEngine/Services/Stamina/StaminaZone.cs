namespace RandomDungeonFighter.CoreGameEngine.Services.Stamina;

/// <summary>
/// Represents the current fatigue zone of a creature based on their stamina ratio.
/// Performance penalties apply progressively from Winded through Spent.
/// </summary>
public enum StaminaZone
{
    /// <summary>Stamina above 60% of maximum. Full performance.</summary>
    Fresh,

    /// <summary>Stamina between 30% and 60% of maximum. Minor speed and damage penalties.</summary>
    Winded,

    /// <summary>Stamina between 10% and 30% of maximum. Significant penalties; costs increased.</summary>
    Fatigued,

    /// <summary>Stamina below 10% of maximum. Severe penalties. Second Wind eligible.</summary>
    Spent,
}
