namespace RandomDungeonFighter.CoreGameEngine.Creatures.Persistance.Snapshots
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
