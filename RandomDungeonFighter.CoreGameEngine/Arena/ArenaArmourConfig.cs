using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>
/// Per-body-part, per-layer armour configuration for the arena.
/// Each body part can independently enable Cloth (LightLayer), Leather (MediumLayer),
/// and Metal (HeavyLayer) layers. Three shared material selectors control which
/// material is used for each layer tier across all body parts.
/// </summary>
public sealed record ArenaArmourConfig(
    // ── Per-layer material selections ───────────────────────────────
    string ClothMaterialId = "mat_cloth",
    string LeatherMaterialId = "mat_leather",
    string MetalMaterialId = "mat_iron",

    // ── Torso (MaxWearSlots = 6: can hold all three layers) ────────
    bool TorsoCloth = false,
    bool TorsoLeather = false,
    bool TorsoMetal = true,

    // ── Head (MaxWearSlots = 3: Cloth+Leather or Metal, not all) ───
    bool HeadCloth = false,
    bool HeadLeather = false,
    bool HeadMetal = true,

    // ── UpperArm (MaxWearSlots = 2: Cloth or Leather only) ─────────
    bool UpperArmCloth = false,
    bool UpperArmLeather = false,

    // ── LowerArm (MaxWearSlots = 2: Cloth or Leather only) ─────────
    bool LowerArmCloth = false,
    bool LowerArmLeather = false,

    // ── UpperLeg (MaxWearSlots = 3: Cloth+Leather or Metal) ────────
    bool UpperLegCloth = false,
    bool UpperLegLeather = false,
    bool UpperLegMetal = false,

    // ── Foot (MaxWearSlots = 2: Cloth or Leather only) ─────────────
    bool FootCloth = false,
    bool FootLeather = false
)
{
    /// <summary>No armour at all.</summary>
    public static ArenaArmourConfig None => new();

    /// <summary>Full plate on torso/head/legs, leather on arms/feet.</summary>
    public static ArenaArmourConfig FullPlate => new(
        TorsoCloth: true, TorsoLeather: true, TorsoMetal: true,
        HeadMetal: true,
        UpperArmLeather: true,
        LowerArmLeather: true,
        UpperLegMetal: true,
        FootLeather: true);

    /// <summary>Leather on torso/legs, cloth on extremities.</summary>
    public static ArenaArmourConfig LeatherSuit => new(
        TorsoCloth: true, TorsoLeather: true,
        UpperArmCloth: true,
        LowerArmCloth: true,
        UpperLegCloth: true, UpperLegLeather: true,
        FootCloth: true);

    /// <summary>Cloth undergarments only.</summary>
    public static ArenaArmourConfig ClothOnly => new(
        TorsoCloth: true,
        UpperArmCloth: true,
        LowerArmCloth: true,
        UpperLegCloth: true,
        FootCloth: true);

    /// <summary>
    /// Returns the enabled layers for a given body part type as a list of
    /// (materialId, layerLabel) tuples in equip order (innermost first).
    /// </summary>
    public System.Collections.Generic.IReadOnlyList<(string MaterialId, string LayerLabel)> GetLayersForPart(BodyPartType partType)
    {
        var layers = new System.Collections.Generic.List<(string, string)>();

        var (cloth, leather, metal) = partType switch
        {
            BodyPartType.Torso => (TorsoCloth, TorsoLeather, TorsoMetal),
            BodyPartType.Head => (HeadCloth, HeadLeather, HeadMetal),
            BodyPartType.UpperArm => (UpperArmCloth, UpperArmLeather, false),
            BodyPartType.LowerArm => (LowerArmCloth, LowerArmLeather, false),
            BodyPartType.UpperLeg => (UpperLegCloth, UpperLegLeather, UpperLegMetal),
            BodyPartType.Foot => (FootCloth, FootLeather, false),
            _ => (false, false, false),
        };

        if (cloth) layers.Add((ClothMaterialId, "Cloth"));
        if (leather) layers.Add((LeatherMaterialId, "Leather"));
        if (metal) layers.Add((MetalMaterialId, "Metal"));

        return layers;
    }

    /// <summary>
    /// Returns true if any body part has at least one armour layer enabled.
    /// </summary>
    public bool HasAnyArmour =>
        TorsoCloth || TorsoLeather || TorsoMetal ||
        HeadCloth || HeadLeather || HeadMetal ||
        UpperArmCloth || UpperArmLeather ||
        LowerArmCloth || LowerArmLeather ||
        UpperLegCloth || UpperLegLeather || UpperLegMetal ||
        FootCloth || FootLeather;
}
