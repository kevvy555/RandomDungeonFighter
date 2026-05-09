namespace RandomDungeonFighter.CoreGameEngine.Items.Common;

/// <summary>
/// Physical condition lifecycle of an item or placed object.
/// Distinct from <see cref="Instances.ItemLifecycleState"/>, which tracks the
/// construction/draft workflow of an item before it is finalised.
/// </summary>
public enum LifecycleState
{
    /// <summary>Fully functional.</summary>
    Active,

    /// <summary>Degraded but still usable.</summary>
    Damaged,

    /// <summary>Non-functional; may yield scrap.</summary>
    Destroyed
}
