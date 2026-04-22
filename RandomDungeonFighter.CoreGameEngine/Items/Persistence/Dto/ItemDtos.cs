using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
    public sealed record ItemInstanceDto(
        string SchemaVersion,
        string DefinitionVersion,
        string ItemId,
        string RootPartId,
        string LifecycleState,
        List<PartInstanceDto> Parts,
        List<ConnectionInstanceDto> Connections)
    {
        /// <summary>True when this item is scrap left over from a destroyed item.</summary>
        public bool IsScrap { get; init; }

        /// <summary>Armour coverage mappings; null for non-armour items.</summary>
        public List<ArmourPartCoverageDto>? ArmourCoverage { get; init; }
    }

    public sealed record PartInstanceDto(
        string PartId,
        string DefinitionId,
        string MaterialId,
        int MQ,
        int AQ,
        TransformDto Transform)
    {
        /// <summary>Compartment data for container-capable parts; null when not a container.</summary>
        public CompartmentDto? Compartment { get; init; }
    }

    public sealed record ConnectionInstanceDto(
        string ParentPartId,
        string ChildPartId,
        string AnchorKind,
        string? AnchorSlotId);

    public sealed record StatusEffectInstanceDto(
        string StatusId,
        string SourceItemId,
        string TargetId,
        int Stacks,
        double RemainingSeconds);

    public sealed record CharacterSnapshotDto(
        string CharacterId,
        double LifeforceCurrent,
        double LifeforceMax,
        double LifeforceRegenPerSecond,
        double CurrentCarryMass,
        double MaxCarryMass,
        double Strength,
        double Dexterity,
        double Intelligence,
        double CraftingSkill);
}
