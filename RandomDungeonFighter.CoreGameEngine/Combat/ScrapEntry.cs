using System;

namespace RandomDungeonFighter.CoreGameEngine.Combat;

/// <summary>
/// Records a worn armour item converted to scrap during severance.
/// Same pattern as <see cref="Items.Containers.ContainerDestructionService"/> scrap creation.
/// </summary>
public sealed class ScrapEntry
{
    /// <summary>Material identifier of the scrap.</summary>
    public Guid MaterialId { get; init; }

    /// <summary>Scrap mass (original mass halved).</summary>
    public double ScrapMass { get; init; }

    /// <summary>Always true for scrap entries.</summary>
    public bool IsScrap { get; init; } = true;
}
