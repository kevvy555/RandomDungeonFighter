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
        List<ConnectionInstanceDto> Connections);

    public sealed record PartInstanceDto(
        string PartId,
        string DefinitionId,
        string MaterialId,
        int MQ,
        int AQ,
        TransformDto Transform);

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
