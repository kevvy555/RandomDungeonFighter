using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Services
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
        StaminaDrainResult Drain(CharacterInstance character, double amount);
        StaminaRegenResult Regenerate(CharacterInstance character, double deltaSeconds);
        bool CanAfford(CharacterInstance character, double amount);
    }
}
