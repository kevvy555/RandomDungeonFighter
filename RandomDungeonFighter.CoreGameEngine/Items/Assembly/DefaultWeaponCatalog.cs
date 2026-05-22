using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;

namespace RandomDungeonFighter.CoreGameEngine.Items.Assembly;

/// <summary>
/// Provides hardcoded starting-weapon templates for player characters.
/// Each builder method creates a fully assembled <see cref="ItemInstance"/>
/// covering one of the primary weapon archetypes (short sword, long sword,
/// axe, spear, hammer, mace). Call <see cref="BuildDefault"/> for a
/// general-purpose starter weapon, or choose a specific archetype.
/// </summary>
public static class DefaultWeaponCatalog
{
    /// <summary>Default material quality for starter weapons.</summary>
    private const int DefaultMQ = 60;

    /// <summary>Default assembly quality for starter weapons.</summary>
    private const int DefaultAQ = 50;

    private static readonly DefinitionId DefaultMaterial = new("mat_iron");
    private const string StructPoleShort = "struct_pole_short";
    private const string StructPoleLong = "struct_pole_long";
    private const string StructHandle = "struct_handle";
    private const string StructGripDagger = "struct_grip_dagger";
    private const string StructHaftSmall = "struct_haft_small";
    private const string StructHaftGreat = "struct_haft_great";
    private const string StructStaff = "struct_staff";
    private const string FinishBladeShort = "finish_blade_short";
    private const string FinishBladeLong = "finish_blade_long";
    private const string FinishBladeDagger = "finish_blade_dagger";
    private const string FinishBladeGreat = "finish_blade_great";
    private const string FinishAxeHead = "finish_axe_head";
    private const string FinishAxeSmall = "finish_axe_small";
    private const string FinishAxeLarge = "finish_axe_large";
    private const string FinishSpearPoint = "finish_spear_point";
    private const string FinishHammerHead = "finish_hammer_head";
    private const string FinishHammerLarge = "finish_hammer_large";
    private const string FinishMaceHead = "finish_mace_head";
    private const string FinishMaceSmall = "finish_mace_small";
    private const string FinishFlailHead = "finish_flail_head";
    private const string FinishPickHead = "finish_pick_head_medium";

    // ── Weapon archetypes ──────────────────────────────────────────────

    /// <summary>Short sword: Handle + Short Blade (Slashing, short range).</summary>
    public static ItemInstance? BuildShortSword(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructHandle, FinishBladeShort);

    /// <summary>Short sword with material override.</summary>
    public static ItemInstance? BuildShortSword(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructHandle, FinishBladeShort, materialId);

    /// <summary>Long sword: Short Pole + Long Blade (Slashing, medium range).</summary>
    public static ItemInstance? BuildLongSword(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructPoleShort, FinishBladeLong);

    /// <summary>Long sword with material override.</summary>
    public static ItemInstance? BuildLongSword(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructPoleShort, FinishBladeLong, materialId);

    /// <summary>Axe: Handle + Axe Head (Slashing, short range).</summary>
    public static ItemInstance? BuildAxe(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructHandle, FinishAxeHead);

    /// <summary>Axe with material override.</summary>
    public static ItemInstance? BuildAxe(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructHandle, FinishAxeHead, materialId);

    /// <summary>Spear: Long Pole + Spear Point (Piercing, long range).</summary>
    public static ItemInstance? BuildSpear(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructPoleLong, FinishSpearPoint);

    /// <summary>Spear with material override.</summary>
    public static ItemInstance? BuildSpear(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructPoleLong, FinishSpearPoint, materialId);

    /// <summary>Hammer: Handle + Hammer Head (Blunt, short range).</summary>
    public static ItemInstance? BuildHammer(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructHandle, FinishHammerHead);

    /// <summary>Hammer with material override.</summary>
    public static ItemInstance? BuildHammer(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructHandle, FinishHammerHead, materialId);

    /// <summary>Mace: Short Pole + Mace Head (Blunt, medium range).</summary>
    public static ItemInstance? BuildMace(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructPoleShort, FinishMaceHead);

    /// <summary>Mace with material override.</summary>
    public static ItemInstance? BuildMace(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructPoleShort, FinishMaceHead, materialId);

    /// <summary>Halberd: Long Pole + Axe Head &amp; Spear Point (dual-head, long range).</summary>
    public static ItemInstance? BuildHalberd(IDefinitionStore defs, EntityId ownerId)
        => BuildDualHeadWeapon(defs, ownerId, StructPoleLong, FinishAxeHead, FinishSpearPoint);

    /// <summary>Halberd with material override.</summary>
    public static ItemInstance? BuildHalberd(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildDualHeadWeapon(defs, ownerId, StructPoleLong, FinishAxeHead, FinishSpearPoint, materialId);

    /// <summary>War Hammer: Short Pole + Hammer Head &amp; Mace Head (dual-head Blunt).</summary>
    public static ItemInstance? BuildWarHammer(IDefinitionStore defs, EntityId ownerId)
        => BuildDualHeadWeapon(defs, ownerId, StructPoleShort, FinishHammerHead, FinishMaceHead);

    /// <summary>War Hammer with material override.</summary>
    public static ItemInstance? BuildWarHammer(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildDualHeadWeapon(defs, ownerId, StructPoleShort, FinishHammerHead, FinishMaceHead, materialId);

    /// <summary>Dagger: Dagger Grip + Dagger Blade (Slashing/Piercing, very short range).</summary>
    public static ItemInstance? BuildDagger(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructGripDagger, FinishBladeDagger);

    /// <summary>Dagger with material override.</summary>
    public static ItemInstance? BuildDagger(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructGripDagger, FinishBladeDagger, materialId);

    /// <summary>Greatsword: Great Haft + Greatsword Blade (Slashing, very long range).</summary>
    public static ItemInstance? BuildGreatsword(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructHaftGreat, FinishBladeGreat);

    /// <summary>Greatsword with material override.</summary>
    public static ItemInstance? BuildGreatsword(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructHaftGreat, FinishBladeGreat, materialId);

    /// <summary>Hatchet: Small Haft + Small Axe Head (Slashing, short range).</summary>
    public static ItemInstance? BuildHatchet(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructHaftSmall, FinishAxeSmall);

    /// <summary>Hatchet with material override.</summary>
    public static ItemInstance? BuildHatchet(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructHaftSmall, FinishAxeSmall, materialId);

    /// <summary>Greataxe: Great Haft + Large Axe Head (Slashing, high impact).</summary>
    public static ItemInstance? BuildGreataxe(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructHaftGreat, FinishAxeLarge);

    /// <summary>Greataxe with material override.</summary>
    public static ItemInstance? BuildGreataxe(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructHaftGreat, FinishAxeLarge, materialId);

    /// <summary>Flail: Short Pole + Flail Head (Blunt, swinging impact).</summary>
    public static ItemInstance? BuildFlail(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructPoleShort, FinishFlailHead);

    /// <summary>Flail with material override.</summary>
    public static ItemInstance? BuildFlail(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructPoleShort, FinishFlailHead, materialId);

    /// <summary>War Pick: Handle + War Pick Head (Piercing anti-armour).</summary>
    public static ItemInstance? BuildWarPick(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructHandle, FinishPickHead);

    /// <summary>War Pick with material override.</summary>
    public static ItemInstance? BuildWarPick(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructHandle, FinishPickHead, materialId);

    /// <summary>Maul: Great Haft + Large Hammer Head (Blunt, two-handed).</summary>
    public static ItemInstance? BuildMaul(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, StructHaftGreat, FinishHammerLarge);

    /// <summary>Maul with material override.</summary>
    public static ItemInstance? BuildMaul(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, StructHaftGreat, FinishHammerLarge, materialId);

    /// <summary>Quarterstaff: Staff + two Small Mace Heads (dual-head blunt).</summary>
    public static ItemInstance? BuildQuarterstaff(IDefinitionStore defs, EntityId ownerId)
        => BuildDualHeadWeapon(defs, ownerId, StructStaff, FinishMaceSmall, FinishMaceSmall);

    /// <summary>Quarterstaff with material override.</summary>
    public static ItemInstance? BuildQuarterstaff(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildDualHeadWeapon(defs, ownerId, StructStaff, FinishMaceSmall, FinishMaceSmall, materialId);

    // ── Default starter weapon ──────────────────────────────────────────

    /// <summary>
    /// Builds the default starting weapon for a new player character.
    /// Currently a short sword (Handle + Short Blade).
    /// </summary>
    public static ItemInstance? BuildDefault(IDefinitionStore defs, EntityId ownerId)
        => BuildShortSword(defs, ownerId);

    /// <summary>
    /// Builds a weapon by archetype display name with an optional material override.
    /// Returns null if the archetype name is not recognised or part definitions are missing.
    /// </summary>
    public static ItemInstance? Build(string archetypeDisplayName, IDefinitionStore defs, EntityId ownerId, DefinitionId? materialOverride = null)
    {
        var mat = materialOverride ?? DefaultMaterial;
        return archetypeDisplayName switch
        {
            "Short Sword" => BuildShortSword(defs, ownerId, mat),
            "Long Sword" => BuildLongSword(defs, ownerId, mat),
            "Axe" => BuildAxe(defs, ownerId, mat),
            "Spear" => BuildSpear(defs, ownerId, mat),
            "Hammer" => BuildHammer(defs, ownerId, mat),
            "Mace" => BuildMace(defs, ownerId, mat),
            "Halberd" => BuildHalberd(defs, ownerId, mat),
            "War Hammer" => BuildWarHammer(defs, ownerId, mat),
            "Dagger" => BuildDagger(defs, ownerId, mat),
            "Greatsword" => BuildGreatsword(defs, ownerId, mat),
            "Hatchet" => BuildHatchet(defs, ownerId, mat),
            "Greataxe" => BuildGreataxe(defs, ownerId, mat),
            "Flail" => BuildFlail(defs, ownerId, mat),
            "War Pick" => BuildWarPick(defs, ownerId, mat),
            "Maul" => BuildMaul(defs, ownerId, mat),
            "Quarterstaff" => BuildQuarterstaff(defs, ownerId, mat),
            _ => null,
        };
    }

    /// <summary>
    /// Returns descriptors for every catalog entry so callers can enumerate the full catalog.
    /// </summary>
    public static IReadOnlyList<WeaponCatalogEntry> GetAllEntries() =>
    [
        new("Short Sword", nameof(BuildShortSword)),
        new("Long Sword", nameof(BuildLongSword)),
        new("Axe", nameof(BuildAxe)),
        new("Spear", nameof(BuildSpear)),
        new("Hammer", nameof(BuildHammer)),
        new("Mace", nameof(BuildMace)),
        new("Halberd", nameof(BuildHalberd)),
        new("War Hammer", nameof(BuildWarHammer)),
        new("Dagger", nameof(BuildDagger)),
        new("Greatsword", nameof(BuildGreatsword)),
        new("Hatchet", nameof(BuildHatchet)),
        new("Greataxe", nameof(BuildGreataxe)),
        new("Flail", nameof(BuildFlail)),
        new("War Pick", nameof(BuildWarPick)),
        new("Maul", nameof(BuildMaul)),
        new("Quarterstaff", nameof(BuildQuarterstaff)),
    ];

    // ── Core builders ───────────────────────────────────────────────────

    private static ItemInstance? BuildWeapon(
        IDefinitionStore defs,
        EntityId ownerId,
        string structuralId,
        string finishingId,
        DefinitionId? materialOverride = null)
    {
        var structDefId = new DefinitionId(structuralId);
        var finishDefId = new DefinitionId(finishingId);
        var materialId = materialOverride ?? DefaultMaterial;

        return WeaponItemAssembler.TryBuildSingleHead(
            defs,
            ownerId,
            structDefId,
            finishDefId,
            materialId,
            DefaultMQ,
            DefaultAQ,
            out var item)
            ? item
            : null;
    }

    private static ItemInstance? BuildDualHeadWeapon(
        IDefinitionStore defs,
        EntityId ownerId,
        string structuralId,
        string finishingId1,
        string finishingId2,
        DefinitionId? materialOverride = null)
    {
        var structDefId = new DefinitionId(structuralId);
        var finishDefId1 = new DefinitionId(finishingId1);
        var finishDefId2 = new DefinitionId(finishingId2);
        var materialId = materialOverride ?? DefaultMaterial;

        return WeaponItemAssembler.TryBuildDualHead(
            defs,
            ownerId,
            structDefId,
            finishDefId1,
            finishDefId2,
            materialId,
            DefaultMQ,
            DefaultAQ,
            out var item)
            ? item
            : null;
    }
}

/// <summary>
/// Describes one weapon archetype in the <see cref="DefaultWeaponCatalog"/>.
/// </summary>
public sealed record WeaponCatalogEntry(string DisplayName, string BuilderMethodName);
