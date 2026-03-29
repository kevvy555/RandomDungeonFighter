namespace RandomDungeonFighter.CoreGameEngine.Services
{
    /// <summary>
    /// Orchestrates a single combat swing through the full combat pipeline:
    /// preconditions, stamina, damage, effects, stress, durability, instability, cascade.
    /// </summary>
    public interface ICombatSwingOrchestrator
    {
        CombatSwingResult ExecuteSwing(CombatSwingRequest request);
    }
}
