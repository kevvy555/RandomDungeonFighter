namespace RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;

/// <summary>
/// Builds a pickup menu and executes per-entry acquisition for a world target.
/// </summary>
public interface IPickupChoiceProvider
{
    bool TryBuildMenu(PickupChoiceContext context, out PickupChoiceMenu menu);

    PickupChoiceResult TryPickupEntry(PickupChoiceContext context, PickupChoiceEntry entry);
}
