using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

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
        => BuildWeapon(defs, ownerId, "struct_handle", "finish_blade_short");

    /// <summary>Short sword with material override.</summary>
    public static ItemInstance? BuildShortSword(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, "struct_handle", "finish_blade_short", materialId);

    /// <summary>Long sword: Short Pole + Long Blade (Slashing, medium range).</summary>
    public static ItemInstance? BuildLongSword(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, "struct_pole_short", "finish_blade_long");

    /// <summary>Long sword with material override.</summary>
    public static ItemInstance? BuildLongSword(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, "struct_pole_short", "finish_blade_long", materialId);

    /// <summary>Axe: Handle + Axe Head (Slashing, short range).</summary>
    public static ItemInstance? BuildAxe(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, "struct_handle", "finish_axe_head");

    /// <summary>Axe with material override.</summary>
    public static ItemInstance? BuildAxe(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, "struct_handle", "finish_axe_head", materialId);

    /// <summary>Spear: Long Pole + Spear Point (Piercing, long range).</summary>
    public static ItemInstance? BuildSpear(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, "struct_pole_long", "finish_spear_point");

    /// <summary>Spear with material override.</summary>
    public static ItemInstance? BuildSpear(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, "struct_pole_long", "finish_spear_point", materialId);

    /// <summary>Hammer: Handle + Hammer Head (Blunt, short range).</summary>
    public static ItemInstance? BuildHammer(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, "struct_handle", "finish_hammer_head");

    /// <summary>Hammer with material override.</summary>
    public static ItemInstance? BuildHammer(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, "struct_handle", "finish_hammer_head", materialId);

    /// <summary>Mace: Short Pole + Mace Head (Blunt, medium range).</summary>
    public static ItemInstance? BuildMace(IDefinitionStore defs, EntityId ownerId)
        => BuildWeapon(defs, ownerId, "struct_pole_short", "finish_mace_head");

    /// <summary>Mace with material override.</summary>
    public static ItemInstance? BuildMace(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildWeapon(defs, ownerId, "struct_pole_short", "finish_mace_head", materialId);

    /// <summary>Halberd: Long Pole + Axe Head &amp; Spear Point (dual-head, long range).</summary>
    public static ItemInstance? BuildHalberd(IDefinitionStore defs, EntityId ownerId)
        => BuildDualHeadWeapon(defs, ownerId, "struct_pole_long", "finish_axe_head", "finish_spear_point");

    /// <summary>Halberd with material override.</summary>
    public static ItemInstance? BuildHalberd(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildDualHeadWeapon(defs, ownerId, "struct_pole_long", "finish_axe_head", "finish_spear_point", materialId);

    /// <summary>War Hammer: Short Pole + Hammer Head &amp; Mace Head (dual-head Blunt).</summary>
    public static ItemInstance? BuildWarHammer(IDefinitionStore defs, EntityId ownerId)
        => BuildDualHeadWeapon(defs, ownerId, "struct_pole_short", "finish_hammer_head", "finish_mace_head");

    /// <summary>War Hammer with material override.</summary>
    public static ItemInstance? BuildWarHammer(IDefinitionStore defs, EntityId ownerId, DefinitionId materialId)
        => BuildDualHeadWeapon(defs, ownerId, "struct_pole_short", "finish_hammer_head", "finish_mace_head", materialId);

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

    /// <summary>
    /// Builds a single-head weapon from a structural root and one finishing part.
    /// </summary>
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

        if (!defs.TryGetPart(structDefId, out var structDef) ||
            !defs.TryGetPart(finishDefId, out var finishDef))
        {
            return null;
        }

        string? anchorSlot = FindFirstMajorAnchor(structDef);

        var rootPartId = EntityId.New();
        var rootPart = CreatePart(rootPartId, structDefId, materialId, DefaultMQ, structDef, 0, 0);

        var finishPartId = EntityId.New();
        double finishY = -(structDef.DefaultHeight * 0.5 + finishDef.DefaultHeight * 0.3);
        var finishPart = CreatePart(finishPartId, finishDefId, materialId, DefaultMQ, finishDef, 0, finishY);

        var itemId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, itemId, rootPartId);
        item.Parts[rootPartId] = rootPart;
        item.Parts[finishPartId] = finishPart;
        item.Connections.Add(new ConnectionInstance(rootPartId, finishPartId, AnchorKind.Major, anchorSlot));
        item.OwnerCharacterId = ownerId;
        item.LifecycleState = ItemLifecycleState.Finalized;
        item.Name = $"{finishDef.DisplayName} on {structDef.DisplayName}";

        return item;
    }

    /// <summary>
    /// Builds a dual-head weapon with two finishing parts attached to the first two Major anchors.
    /// </summary>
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

        if (!defs.TryGetPart(structDefId, out var structDef) ||
            !defs.TryGetPart(finishDefId1, out var finishDef1) ||
            !defs.TryGetPart(finishDefId2, out var finishDef2))
        {
            return null;
        }

        var majorAnchors = new List<string>();
        foreach (var anchor in structDef.Anchors)
        {
            if (anchor.Kind == AnchorKind.Major)
                majorAnchors.Add(anchor.AnchorSlotId);
        }

        if (majorAnchors.Count < 2)
            return null;

        var rootPartId = EntityId.New();
        var rootPart = CreatePart(rootPartId, structDefId, materialId, DefaultMQ, structDef, 0, 0);

        var finishPartId1 = EntityId.New();
        double finishY1 = -(structDef.DefaultHeight * 0.5 + finishDef1.DefaultHeight * 0.3);
        var finishPart1 = CreatePart(finishPartId1, finishDefId1, materialId, DefaultMQ, finishDef1, 0, finishY1);

        var finishPartId2 = EntityId.New();
        double finishY2 = structDef.DefaultHeight * 0.5 + finishDef2.DefaultHeight * 0.3;
        var finishPart2 = CreatePart(finishPartId2, finishDefId2, materialId, DefaultMQ, finishDef2, 0, finishY2);

        var itemId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, itemId, rootPartId);
        item.Parts[rootPartId] = rootPart;
        item.Parts[finishPartId1] = finishPart1;
        item.Parts[finishPartId2] = finishPart2;
        item.Connections.Add(new ConnectionInstance(rootPartId, finishPartId1, AnchorKind.Major, majorAnchors[0]));
        item.Connections.Add(new ConnectionInstance(rootPartId, finishPartId2, AnchorKind.Major, majorAnchors[1]));
        item.OwnerCharacterId = ownerId;
        item.LifecycleState = ItemLifecycleState.Finalized;
        item.Name = $"{finishDef1.DisplayName} & {finishDef2.DisplayName} on {structDef.DisplayName}";

        return item;
    }

    // ── Helpers ──────────────────────────────────────────────────────────

    private static string? FindFirstMajorAnchor(PartDef def)
    {
        foreach (var anchor in def.Anchors)
        {
            if (anchor.Kind == AnchorKind.Major)
                return anchor.AnchorSlotId;
        }
        return null;
    }

    private static ItemPartComponent CreatePart(
        EntityId partId,
        DefinitionId defId,
        DefinitionId materialId,
        int mq,
        PartDef def,
        double offsetX,
        double offsetY)
    {
        return new ItemPartComponent(
            partId,
            defId,
            materialId,
            mq,
            aq: DefaultAQ,
            Transform3D.From2D(new Transform2D(offsetX, offsetY, 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: def.DefaultWidth,
            height: def.DefaultHeight,
            depth: def.DefaultDepth);
    }
}

/// <summary>
/// Describes one weapon archetype in the <see cref="DefaultWeaponCatalog"/>.
/// </summary>
public sealed record WeaponCatalogEntry(string DisplayName, string BuilderMethodName);
