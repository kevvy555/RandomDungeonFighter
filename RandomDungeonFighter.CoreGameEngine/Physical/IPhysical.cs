namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Read-only contract for any object that occupies physical space and has mass.
/// Mass is derived from dimensions and material density: Mass = Density × Volume.
/// </summary>
public interface IPhysical
{
    /// <summary>Mass in kilograms. Derived from Density × Volume.</summary>
    double Mass { get; }

    /// <summary>Volume in cubic metres. Derived from Width × Height × Depth.</summary>
    double Volume { get; }

    /// <summary>Material density in kg/m³.</summary>
    double Density { get; }
}
