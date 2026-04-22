namespace RandomDungeonFighter.CoreGameEngine.Physical.Body;

/// <summary>
/// Type of blood a creature has. Affects splatter visuals and potential combat interactions.
/// </summary>
public enum BloodType
{
    Normal,
    Acidic
}

/// <summary>
/// Tracks a creature's blood volume and type. Death occurs when <see cref="CurrentVolume"/>
/// reaches zero. Blood volume is proportional to creature mass.
/// </summary>
public sealed class BloodState
{
    /// <summary>Blood volume proportionality constant (litres per kg of body mass, ~0.07 for mammals).</summary>
    public const double BloodVolumePerKg = 0.07;

    /// <summary>Total blood volume at full health (litres). Derived from creature mass at creation.</summary>
    public double TotalVolume { get; set; }

    /// <summary>Current blood volume remaining (litres). Decreases from bleeding wounds.</summary>
    public double CurrentVolume { get; set; }

    /// <summary>Type of blood (Normal, Acidic, etc.).</summary>
    public BloodType Type { get; set; } = BloodType.Normal;

    /// <summary>Blood colour for rendering splatters (RGBA packed as uint). Default red.</summary>
    public uint BloodColorPacked { get; set; } = 0xFF0000FF; // Red, full alpha

    /// <summary>Ratio of current to total blood volume (0.0 = dead, 1.0 = full).</summary>
    public double BloodRatio => TotalVolume > 0.0 ? CurrentVolume / TotalVolume : 0.0;

    /// <summary>True when blood loss is lethal (no blood remaining).</summary>
    public bool IsLethalLoss => CurrentVolume <= 0.0;

    /// <summary>
    /// Creates a blood state from creature mass using the standard proportionality constant.
    /// </summary>
    public static BloodState FromMass(double creatureMassKg, BloodType type = BloodType.Normal,
        uint bloodColorPacked = 0xFF0000FF)
    {
        var totalVolume = creatureMassKg * BloodVolumePerKg;
        return new BloodState
        {
            TotalVolume = totalVolume,
            CurrentVolume = totalVolume,
            Type = type,
            BloodColorPacked = bloodColorPacked
        };
    }
}
