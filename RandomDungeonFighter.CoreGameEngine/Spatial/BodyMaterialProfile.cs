using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Spatial;

/// <summary>
/// Configures the natural material composition of a celestial body.
/// Each body can have a unique profile controlling what rock, ore, and
/// soft ground materials appear at different depths.
/// </summary>
/// <param name="DefaultMaterialId">Base material for undifferentiated rock (used when no depth band matches).</param>
/// <param name="DepthBands">Ordered list of depth-based material bands, evaluated top-to-bottom.</param>
public sealed record BodyMaterialProfile(
    DefinitionId DefaultMaterialId,
    IReadOnlyList<DepthBand> DepthBands)
{
    /// <summary>
    /// Creates a default Earth-like profile with granite as the base rock,
    /// soft materials near the surface, and common ore veins at depth.
    /// </summary>
    public static BodyMaterialProfile CreateDefault()
    {
        var granite = new DefinitionId("mat_granite");
        return new BodyMaterialProfile(
            DefaultMaterialId: granite,
            DepthBands:
            [
                // Near-surface: dirt/gravel with clay pockets
                new DepthBand(
                    MinDepthPercent: 0.0f,
                    MaxDepthPercent: 0.05f,
                    PrimaryMaterialId: new DefinitionId("mat_dirt"),
                    VeinEntries:
                    [
                        new VeinEntry(new DefinitionId("mat_gravel"), Chance: 0.3f, NoiseFrequency: 4.0f, NoiseThreshold: 0.6f),
                        new VeinEntry(new DefinitionId("mat_clay"), Chance: 0.15f, NoiseFrequency: 3.0f, NoiseThreshold: 0.7f)
                    ]),

                // Shallow rock: sandstone with coal veins
                new DepthBand(
                    MinDepthPercent: 0.05f,
                    MaxDepthPercent: 0.2f,
                    PrimaryMaterialId: new DefinitionId("mat_sandstone"),
                    VeinEntries:
                    [
                        new VeinEntry(new DefinitionId("mat_coal"), Chance: 0.12f, NoiseFrequency: 5.0f, NoiseThreshold: 0.65f),
                        new VeinEntry(new DefinitionId("mat_copper_ore"), Chance: 0.08f, NoiseFrequency: 6.0f, NoiseThreshold: 0.72f)
                    ]),

                // Mid rock: limestone with iron and copper
                new DepthBand(
                    MinDepthPercent: 0.2f,
                    MaxDepthPercent: 0.5f,
                    PrimaryMaterialId: new DefinitionId("mat_limestone"),
                    VeinEntries:
                    [
                        new VeinEntry(new DefinitionId("mat_iron_ore"), Chance: 0.1f, NoiseFrequency: 5.5f, NoiseThreshold: 0.68f),
                        new VeinEntry(new DefinitionId("mat_copper_ore"), Chance: 0.06f, NoiseFrequency: 6.0f, NoiseThreshold: 0.74f)
                    ]),

                // Deep rock: granite/basalt with gold and iron
                new DepthBand(
                    MinDepthPercent: 0.5f,
                    MaxDepthPercent: 0.8f,
                    PrimaryMaterialId: granite,
                    VeinEntries:
                    [
                        new VeinEntry(new DefinitionId("mat_iron_ore"), Chance: 0.08f, NoiseFrequency: 5.0f, NoiseThreshold: 0.7f),
                        new VeinEntry(new DefinitionId("mat_gold_ore"), Chance: 0.04f, NoiseFrequency: 7.0f, NoiseThreshold: 0.78f),
                        new VeinEntry(new DefinitionId("mat_basalt"), Chance: 0.15f, NoiseFrequency: 3.0f, NoiseThreshold: 0.55f)
                    ]),

                // Core: basalt/obsidian ore with rare materials
                new DepthBand(
                    MinDepthPercent: 0.8f,
                    MaxDepthPercent: 1.0f,
                    PrimaryMaterialId: new DefinitionId("mat_basalt"),
                    VeinEntries:
                    [
                        new VeinEntry(new DefinitionId("mat_obsidian_ore"), Chance: 0.2f, NoiseFrequency: 4.0f, NoiseThreshold: 0.6f),
                        new VeinEntry(new DefinitionId("mat_gold_ore"), Chance: 0.06f, NoiseFrequency: 7.0f, NoiseThreshold: 0.75f)
                    ])
            ]);
    }
}

/// <summary>
/// A depth-based material band within a celestial body. Depths are expressed as
/// a fraction (0–1) of the body's radius, where 0 is the surface and 1 is the centre.
/// </summary>
/// <param name="MinDepthPercent">Start of the band (0 = surface).</param>
/// <param name="MaxDepthPercent">End of the band (1 = centre).</param>
/// <param name="PrimaryMaterialId">Main rock type filling this depth range.</param>
/// <param name="VeinEntries">Possible ore or secondary material veins within this band.</param>
public sealed record DepthBand(
    float MinDepthPercent,
    float MaxDepthPercent,
    DefinitionId PrimaryMaterialId,
    IReadOnlyList<VeinEntry> VeinEntries);

/// <summary>
/// An ore or secondary material vein that can appear within a <see cref="DepthBand"/>.
/// Noise parameters control vein size and rarity.
/// </summary>
/// <param name="MaterialId">The vein material.</param>
/// <param name="Chance">Base probability (0–1) that this vein type appears.</param>
/// <param name="NoiseFrequency">Controls vein size — higher values produce smaller, more frequent veins.</param>
/// <param name="NoiseThreshold">Noise value above which the vein material replaces the band primary (higher = rarer).</param>
public sealed record VeinEntry(
    DefinitionId MaterialId,
    float Chance,
    float NoiseFrequency,
    float NoiseThreshold);
