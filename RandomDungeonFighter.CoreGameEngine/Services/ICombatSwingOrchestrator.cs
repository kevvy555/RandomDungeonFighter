namespace RandomDungeonFighter.CoreGameEngine.Services
{
    /// <summary>
    /// Orchestrates a single mining swing through the weapon-stress pipeline:
    /// preconditions, stamina, damage, effects, stress, durability, instability, cascade.
    /// </summary>
    public interface IMiningSwingOrchestrator
    {
        MiningSwingResult ExecuteSwing(MiningSwingRequest request);
    }
}
