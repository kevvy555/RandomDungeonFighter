namespace RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto
{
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
