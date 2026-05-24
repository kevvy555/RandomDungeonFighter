namespace RandomDungeonFighter.GraphicsEngine.Services.Mining;

/// <summary>
/// Underground mining swing phase transitions extracted from <see cref="Scenes.MiningSwingHandler"/>.
/// </summary>
internal static class MiningSwingPhasePolicy
{
    public static bool ShouldClearUndergroundSession(bool limbSwingActive) =>
        !limbSwingActive;

    public static bool ShouldSkipRecoveringContactSampling(UndergroundMiningSwingPhase phase) =>
        phase == UndergroundMiningSwingPhase.Recovering;

    public static bool ShouldSampleStrikingContacts(
        UndergroundMiningSwingPhase phase,
        bool limbSwingActive) =>
        limbSwingActive && phase != UndergroundMiningSwingPhase.Recovering;

    public static UndergroundMiningSwingPhase PhaseAfterWallHit =>
        UndergroundMiningSwingPhase.Recovering;

    public static UndergroundMiningSwingPhase InitialUndergroundPhase =>
        UndergroundMiningSwingPhase.Striking;

    public static bool CanProcessDigClick(
        bool mousePressed,
        float digCooldown,
        bool hasWeapon,
        bool underground,
        bool hasHoverTile,
        bool mouseOverHud)
    {
        if (!mousePressed)
            return false;
        if (digCooldown > 0f)
            return false;
        if (!hasWeapon)
            return false;
        return CanExecuteSwing(mouseOverHud, underground, hasHoverTile);
    }

    public static bool CanExecuteSwing(bool mouseOverHud, bool underground, bool hasHoverTile) =>
        !mouseOverHud && (underground || hasHoverTile);

    public static float NoWeaponDigCooldownSeconds => 0.25f;
}
