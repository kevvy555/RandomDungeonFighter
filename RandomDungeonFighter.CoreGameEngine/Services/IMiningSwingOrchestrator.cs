namespace RandomDungeonFighter.CoreGameEngine.Services
{
    /// <summary>
    /// Orchestrates a single mining swing through the full combat pipeline:
    /// preconditions, stamina, damage, effects, stress, durability, instability, cascade.
    /// </summary>
    public interface IMiningSwingOrchestrator
    {
        MiningSwingResult ExecuteSwing(MiningSwingRequest request);
    }
}
