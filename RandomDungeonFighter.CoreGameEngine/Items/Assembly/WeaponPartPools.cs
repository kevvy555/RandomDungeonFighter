using System.Collections.Generic;

namespace RandomDungeonFighter.CoreGameEngine.Items.Assembly;

/// <summary>
/// Shared structural and finishing part ids for procedural weapons and the
/// <see cref="DefaultWeaponCatalog"/>. Keeps catalog archetypes and monster RNG aligned.
/// </summary>
public static class WeaponPartPools
{
    public const string StructPoleShort = "struct_pole_short";
    public const string StructPoleLong = "struct_pole_long";
    public const string StructHandle = "struct_handle";

    public const string FinishBladeShort = "finish_blade_short";
    public const string FinishBladeLong = "finish_blade_long";
    public const string FinishAxeHead = "finish_axe_head";
    public const string FinishSpearPoint = "finish_spear_point";
    public const string FinishHammerHead = "finish_hammer_head";
    public const string FinishMaceHead = "finish_mace_head";

    /// <summary>Structural roots used for random monster weapons.</summary>
    public static readonly IReadOnlyList<string> StructuralPartIds =
    [
        StructPoleShort,
        StructPoleLong,
        StructHandle
    ];

    /// <summary>Finishing parts used for random monster weapons.</summary>
    public static readonly IReadOnlyList<string> FinishingPartIds =
    [
        FinishBladeShort,
        FinishBladeLong,
        FinishAxeHead,
        FinishSpearPoint,
        FinishHammerHead,
        FinishMaceHead
    ];
}
