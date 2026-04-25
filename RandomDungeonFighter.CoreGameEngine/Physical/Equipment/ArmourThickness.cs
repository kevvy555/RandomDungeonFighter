namespace RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

/// <summary>
/// Armour <see cref="ArmourPartCoverage.ThicknessAtPart"/> is stored in millimetres.
/// Combat formulas that were tuned per metre thickness convert via this helper.
/// </summary>
public static class ArmourThickness
{
    public const float MinimumMillimetres = 0.01f;

    /// <summary>Converts stored millimetres to metres for absorption and wear scaling.</summary>
    public static double ToMetres(float thicknessMillimetres) =>
        System.Math.Max(thicknessMillimetres / 1000.0, 1e-9);
}
