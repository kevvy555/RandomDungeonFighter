using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Services.Stamina
{
    public sealed record StaminaDrainResult(
        double Drained,
        double Remaining,
        bool Exhausted);

    public sealed record StaminaRegenResult(
        double Regenerated,
        double Current);

    public interface IStaminaService
    {
        StaminaDrainResult Drain(ICreatureStats character, double amount);
        StaminaRegenResult Regenerate(ICreatureStats character, double deltaSeconds);
        bool CanAfford(ICreatureStats character, double amount);
    }
}
