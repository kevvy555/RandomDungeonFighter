namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Snapshots
{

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
