using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Physical;

/// <summary>
/// Abstract base for any object that occupies physical space.
/// Mass is derived from material density and dimensions: Mass = Density × Volume = Density × (Width × Height × Depth).
/// </summary>
public abstract class PhysicalBase : IPhysical
{
    /// <summary>Width in metres.</summary>
    public double Width { get; set; }

    /// <summary>Height in metres.</summary>
    public double Height { get; set; }

    /// <summary>Depth in metres.</summary>
    public double Depth { get; set; }

    /// <summary>The material this object is made of.</summary>
    public DefinitionId MaterialId { get; set; }

    /// <summary>
    /// Delegate used to resolve material density from a <see cref="DefinitionId"/>.
    /// Injected at construction to avoid a hard dependency on <see cref="Items.Definitions.IDefinitionStore"/>.
    /// Composites that override <see cref="Density"/> do not need this set.
    /// </summary>
    protected Func<DefinitionId, double>? DensityResolver { get; set; }

    /// <summary>True when a <see cref="DensityResolver"/> has been injected and mass can be computed from dimensions.</summary>
    public bool HasDensityResolver => DensityResolver != null;

    /// <summary>Volume in cubic metres: Width × Height × Depth.</summary>
    public virtual double Volume => Width * Height * Depth;

    /// <summary>
    /// Material density in kg/m³. Resolved via <see cref="DensityResolver"/> if set;
    /// otherwise returns 0. Composites override this to return a weighted or summed value.
    /// </summary>
    public virtual double Density => DensityResolver?.Invoke(MaterialId) ?? 0.0;

    /// <summary>Mass in kilograms: Density × Volume.</summary>
    public virtual double Mass => Density * Volume;
}
