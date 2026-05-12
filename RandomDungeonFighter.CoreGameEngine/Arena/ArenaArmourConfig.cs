using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.Arena;

/// <summary>
/// Per-body-part, per-layer armour configuration for the arena.
/// Each body part can independently enable Cloth (LightLayer), Leather (MediumLayer),
/// and Metal (HeavyLayer) layers. Three shared material selectors control which
/// material is used for each layer tier across all body parts.
/// </summary>
public sealed record ArenaArmourConfig(
    string ClothMaterialId = "mat_cloth",
    string LeatherMaterialId = "mat_leather",
    string MetalMaterialId = "mat_iron",
    Dictionary<string, ArenaArmourLayerSelection>? LayerSelections = null)
{
    private const string AnySideToken = "*";

    /// <summary>No armour at all.</summary>
    public static ArenaArmourConfig None => new(LayerSelections: new Dictionary<string, ArenaArmourLayerSelection>(StringComparer.Ordinal));

    /// <summary>Full plate on torso/head/legs, leather on arms/feet.</summary>
    public static ArenaArmourConfig FullPlate => FromEntries(
        (BodyPartType.Torso, null, new ArenaArmourLayerSelection(Cloth: true, Leather: true, Metal: true)),
        (BodyPartType.Head, null, new ArenaArmourLayerSelection(Metal: true)),
        (BodyPartType.UpperArm, 0, new ArenaArmourLayerSelection(Leather: true)),
        (BodyPartType.UpperArm, 1, new ArenaArmourLayerSelection(Leather: true)),
        (BodyPartType.LowerArm, 0, new ArenaArmourLayerSelection(Leather: true)),
        (BodyPartType.LowerArm, 1, new ArenaArmourLayerSelection(Leather: true)),
        (BodyPartType.UpperLeg, 0, new ArenaArmourLayerSelection(Metal: true)),
        (BodyPartType.UpperLeg, 1, new ArenaArmourLayerSelection(Metal: true)),
        (BodyPartType.Foot, 0, new ArenaArmourLayerSelection(Leather: true)),
        (BodyPartType.Foot, 1, new ArenaArmourLayerSelection(Leather: true)));

    /// <summary>Leather on torso/legs, cloth on extremities.</summary>
    public static ArenaArmourConfig LeatherSuit => FromEntries(
        (BodyPartType.Torso, null, new ArenaArmourLayerSelection(Cloth: true, Leather: true)),
        (BodyPartType.UpperArm, 0, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.UpperArm, 1, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.LowerArm, 0, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.LowerArm, 1, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.UpperLeg, 0, new ArenaArmourLayerSelection(Cloth: true, Leather: true)),
        (BodyPartType.UpperLeg, 1, new ArenaArmourLayerSelection(Cloth: true, Leather: true)),
        (BodyPartType.Foot, 0, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.Foot, 1, new ArenaArmourLayerSelection(Cloth: true)));

    /// <summary>Cloth undergarments only.</summary>
    public static ArenaArmourConfig ClothOnly => FromEntries(
        (BodyPartType.Torso, null, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.UpperArm, 0, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.UpperArm, 1, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.LowerArm, 0, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.LowerArm, 1, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.UpperLeg, 0, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.UpperLeg, 1, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.Foot, 0, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.Foot, 1, new ArenaArmourLayerSelection(Cloth: true)));

    /// <summary>
    /// New player starter: cloth on torso, arms, and legs; feet get cloth then leather (socks/shoes).
    /// No head, hands, fingers, or metal.
    /// </summary>
    public static ArenaArmourConfig StarterClothing => FromEntries(
        (BodyPartType.Torso, null, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.UpperArm, 0, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.UpperArm, 1, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.LowerArm, 0, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.LowerArm, 1, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.UpperLeg, 0, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.UpperLeg, 1, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.LowerLeg, 0, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.LowerLeg, 1, new ArenaArmourLayerSelection(Cloth: true)),
        (BodyPartType.Foot, 0, new ArenaArmourLayerSelection(Cloth: true, Leather: true)),
        (BodyPartType.Foot, 1, new ArenaArmourLayerSelection(Cloth: true, Leather: true)));

    /// <summary>
    /// Returns the enabled layers for a body part + side as a list of
    /// (materialId, layerLabel) tuples in equip order (innermost first).
    /// </summary>
    public IReadOnlyList<(string MaterialId, string LayerLabel)> GetLayersForPart(BodyPartType partType, int sideIndex)
    {
        var layers = new List<(string, string)>();
        var key = BuildSelectionKey(partType, sideIndex);
        ArenaArmourLayerSelection? selected = null;
        if ((LayerSelections?.TryGetValue(key, out selected) ?? false) == false)
        {
            // Optional convenience fallback: if a caller stored a shared slot for both sides, honor it.
            var anySideKey = BuildSelectionKey(partType, null);
            LayerSelections?.TryGetValue(anySideKey, out selected);
        }

        if (selected is null)
            return layers;

        if (selected.Cloth) layers.Add((ClothMaterialId, "Cloth"));
        if (selected.Leather) layers.Add((LeatherMaterialId, "Leather"));
        if (selected.Metal) layers.Add((MetalMaterialId, "Metal"));

        return layers;
    }

    /// <summary>
    /// Returns true if any body part has at least one armour layer enabled.
    /// </summary>
    public bool HasAnyArmour =>
        LayerSelections is { Count: > 0 }
        && LayerSelections.Values.Any(v => v.Cloth || v.Leather || v.Metal);

    public static string BuildSelectionKey(BodyPartType partType, int? sideIndex)
        => string.Create(System.Globalization.CultureInfo.InvariantCulture, $"{partType}:{(sideIndex.HasValue ? sideIndex.Value.ToString(System.Globalization.CultureInfo.InvariantCulture) : AnySideToken)}");

    private static ArenaArmourConfig FromEntries(params (BodyPartType PartType, int? SideIndex, ArenaArmourLayerSelection Selection)[] entries)
    {
        var dict = new Dictionary<string, ArenaArmourLayerSelection>(StringComparer.Ordinal);
        foreach (var (partType, sideIndex, selection) in entries)
            dict[BuildSelectionKey(partType, sideIndex)] = selection;
        return new ArenaArmourConfig(LayerSelections: dict);
    }
}

public sealed record ArenaArmourLayerSelection(
    bool Cloth = false,
    bool Leather = false,
    bool Metal = false);
