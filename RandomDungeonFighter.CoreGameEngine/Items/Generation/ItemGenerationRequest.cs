using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Items.Generation;

/// <summary>
/// Describes a single item to be generated. Carries enough context for
/// <see cref="ItemGenerator"/> to build the item and for an equip strategy
/// to decide how to attach it to a creature.
/// </summary>
public sealed class ItemGenerationRequest
{
    /// <summary>How to assemble the item (single-part, multi-part weapon, etc.).</summary>
    public required ItemAssemblyMode AssemblyMode { get; init; }

    /// <summary>Root (or structural) part definition.</summary>
    public required DefinitionId RootPartDefinitionId { get; init; }

    /// <summary>Material for all parts.</summary>
    public required DefinitionId MaterialId { get; init; }

    /// <summary>Manufacturing quality (typically 50–100).</summary>
    public required int MQ { get; init; }

    /// <summary>Assembly quality (typically 50).</summary>
    public int AQ { get; init; } = 50;

    /// <summary>First finishing part definition (weapons only).</summary>
    public DefinitionId? FinishingPartId1 { get; init; }

    /// <summary>Second finishing part definition (dual-head weapons only).</summary>
    public DefinitionId? FinishingPartId2 { get; init; }

    /// <summary>Target body part type for equipping (armour only).</summary>
    public BodyPartType? TargetBodyPartType { get; init; }

    /// <summary>Material category label for wear-layer resolution (e.g. "Cloth", "Leather", "Metal").</summary>
    public string? MaterialCategory { get; init; }

    /// <summary>Whether the generated item is wearable.</summary>
    public bool IsWearable { get; init; }
}

/// <summary>
/// How <see cref="ItemGenerator"/> should assemble parts into the final item.
/// </summary>
public enum ItemAssemblyMode
{
    /// <summary>A single root part with no connections (armour, furniture, simple items).</summary>
    SinglePart,

    /// <summary>A structural root + one finishing part (single-head weapon).</summary>
    WeaponSingleHead,

    /// <summary>A structural root + two finishing parts (dual-head weapon).</summary>
    WeaponDualHead,
}
