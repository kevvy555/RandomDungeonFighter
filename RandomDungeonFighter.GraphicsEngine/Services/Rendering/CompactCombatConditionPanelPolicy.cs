using System;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Layout constants and sizing for <see cref="CompactCombatConditionPanel"/>.
/// </summary>
public static class CompactCombatConditionPanelPolicy
{
    public const float TopPadPixels = 16f;
    public const float BottomReserveForQuitPixels = 90f;
    public const float MinPanelViewportHeightPixels = 320f;
    public const float PanelTopPadPixels = 16f;
    public const float PanelLeftPadPixels = 20f;
    public const float SectionRowPadTopPixels = 4f;
    public const float BodySectionRowPadTopPixels = 2f;

    public static float ComputePanelViewportHeight(float stageHeight) =>
        Math.Max(MinPanelViewportHeightPixels, stageHeight - TopPadPixels - BottomReserveForQuitPixels);

    public static bool ShouldShowArmourSilhouette(bool woundViewChecked, bool armourViewChecked) =>
        armourViewChecked && !woundViewChecked;

    public static (bool WoundChecked, bool ArmourChecked) ResolveViewModeAfterWoundToggle(bool woundChecked)
    {
        if (woundChecked)
            return (true, false);
        return (true, false);
    }

    public static (bool WoundChecked, bool ArmourChecked) ResolveViewModeAfterArmourToggle(bool armourChecked) =>
        armourChecked ? (false, true) : (true, false);
}
