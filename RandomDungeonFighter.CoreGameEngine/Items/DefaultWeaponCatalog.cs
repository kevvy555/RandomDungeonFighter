using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Assembly;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items;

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

    // ── Weapon archetypes ──────────────────────────────────────────────

    /// <summary>Short sword: Handle + Short Blade (Slashing, short range).</summary>
    public static ItemInstance? BuildShortSword(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructHandle, WeaponPartPools.FinishBladeShort);

    /// <summary>Short sword with material override.</summary>
    public static ItemInstance? BuildShortSword(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructHandle, WeaponPartPools.FinishBladeShort, materialId);

    /// <summary>Long sword: Short Pole + Long Blade (Slashing, medium range).</summary>
    public static ItemInstance? BuildLongSword(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructPoleShort, WeaponPartPools.FinishBladeLong);

    /// <summary>Long sword with material override.</summary>
    public static ItemInstance? BuildLongSword(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructPoleShort, WeaponPartPools.FinishBladeLong, materialId);

    /// <summary>Axe: Handle + Axe Head (Slashing, short range).</summary>
    public static ItemInstance? BuildAxe(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructHandle, WeaponPartPools.FinishAxeHead);

    /// <summary>Axe with material override.</summary>
    public static ItemInstance? BuildAxe(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructHandle, WeaponPartPools.FinishAxeHead, materialId);

    /// <summary>Spear: Long Pole + Spear Point (Piercing, long range).</summary>
    public static ItemInstance? BuildSpear(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructPoleLong, WeaponPartPools.FinishSpearPoint);

    /// <summary>Spear with material override.</summary>
    public static ItemInstance? BuildSpear(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructPoleLong, WeaponPartPools.FinishSpearPoint, materialId);

    /// <summary>Hammer: Handle + Hammer Head (Blunt, short range).</summary>
    public static ItemInstance? BuildHammer(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructHandle, WeaponPartPools.FinishHammerHead);

    /// <summary>Hammer with material override.</summary>
    public static ItemInstance? BuildHammer(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructHandle, WeaponPartPools.FinishHammerHead, materialId);

    /// <summary>Mace: Short Pole + Mace Head (Blunt, medium range).</summary>
    public static ItemInstance? BuildMace(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructPoleShort, WeaponPartPools.FinishMaceHead);

    /// <summary>Mace with material override.</summary>
    public static ItemInstance? BuildMace(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, WeaponPartPools.StructPoleShort, WeaponPartPools.FinishMaceHead, materialId);

    /// <summary>Halberd: Long Pole + Axe Head &amp; Spear Point (dual-head, long range).</summary>
    public static ItemInstance? BuildHalberd(IDefinitionStore defs, EntityId ownerId)
        => BuildDualHeadWeapon(defs, ownerId, WeaponPartPools.StructPoleLong, WeaponPartPools.FinishAxeHead, WeaponPartPools.FinishSpearPoint);

    /// <summary>Halberd with material override.</summary>
    public static ItemInstance? BuildHalberd(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildDualHeadWeapon(defs, ownerId, WeaponPartPools.StructPoleLong, WeaponPartPools.FinishAxeHead, WeaponPartPools.FinishSpearPoint, materialId);

    /// <summary>War Hammer: Short Pole + Hammer Head &amp; Mace Head (dual-head Blunt).</summary>
    public static ItemInstance? BuildWarHammer(IDefinitionStore defs, EntityId ownerId)
        => BuildDualHeadWeapon(defs, ownerId, WeaponPartPools.StructPoleShort, WeaponPartPools.FinishHammerHead, WeaponPartPools.FinishMaceHead);

    /// <summary>War Hammer with material override.</summary>
    public static ItemInstance? BuildWarHammer(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildDualHeadWeapon(defs, ownerId, WeaponPartPools.StructPoleShort, WeaponPartPools.FinishHammerHead, WeaponPartPools.FinishMaceHead, materialId);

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
