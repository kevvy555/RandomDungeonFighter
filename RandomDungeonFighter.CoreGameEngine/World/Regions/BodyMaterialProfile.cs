using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

using RandomDungeonFighter.CoreGameEngine.World.Spatial;
using RandomDungeonFighter.CoreGameEngine.World.Collision;
using RandomDungeonFighter.CoreGameEngine.World.Generation;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.CoreGameEngine.World.ContentProviders;
using RandomDungeonFighter.CoreGameEngine.World.Navigation;
using RandomDungeonFighter.CoreGameEngine.World.Adapters;
namespace RandomDungeonFighter.CoreGameEngine.World.Regions;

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
                        new VeinEntry(new DefinitionId("mat_gravel"), CellSize: 12, SpawnChance: 0.7f,  MinRadius: 1f, MaxRadius: 6f, SizeExponent: 3f, Rarity: 1.0f),
                        new VeinEntry(new DefinitionId("mat_clay"),   CellSize: 14, SpawnChance: 0.6f,  MinRadius: 1f, MaxRadius: 5f, SizeExponent: 3f, Rarity: 1.0f)
                    ]),

                // Shallow rock: sandstone with coal veins
                new DepthBand(
                    MinDepthPercent: 0.05f,
                    MaxDepthPercent: 0.2f,
                    PrimaryMaterialId: new DefinitionId("mat_sandstone"),
                    VeinEntries:
                    [
                        new VeinEntry(new DefinitionId("mat_coal"),       CellSize: 14, SpawnChance: 0.7f,  MinRadius: 1f, MaxRadius: 8f,  SizeExponent: 3f,   Rarity: 1.0f),
                        new VeinEntry(new DefinitionId("mat_copper_ore"), CellSize: 18, SpawnChance: 0.6f,  MinRadius: 1f, MaxRadius: 6f,  SizeExponent: 3.5f, Rarity: 2.0f)
                    ]),

                // Mid rock: limestone with iron and copper
                new DepthBand(
                    MinDepthPercent: 0.2f,
                    MaxDepthPercent: 0.5f,
                    PrimaryMaterialId: new DefinitionId("mat_limestone"),
                    VeinEntries:
                    [
                        new VeinEntry(new DefinitionId("mat_iron_ore"),   CellSize: 16, SpawnChance: 0.65f, MinRadius: 1f, MaxRadius: 8f,  SizeExponent: 3f,   Rarity: 1.5f),
                        new VeinEntry(new DefinitionId("mat_copper_ore"), CellSize: 20, SpawnChance: 0.55f, MinRadius: 1f, MaxRadius: 6f,  SizeExponent: 3.5f, Rarity: 2.0f)
                    ]),

                // Deep rock: granite/basalt with gold and iron
                new DepthBand(
                    MinDepthPercent: 0.5f,
                    MaxDepthPercent: 0.8f,
                    PrimaryMaterialId: granite,
                    VeinEntries:
                    [
                        new VeinEntry(new DefinitionId("mat_iron_ore"), CellSize: 18, SpawnChance: 0.6f,  MinRadius: 1f, MaxRadius: 7f,  SizeExponent: 3f,   Rarity: 1.5f),
                        new VeinEntry(new DefinitionId("mat_gold_ore"), CellSize: 22, SpawnChance: 0.5f,  MinRadius: 1f, MaxRadius: 5f,  SizeExponent: 4f,   Rarity: 5.0f),
                        new VeinEntry(new DefinitionId("mat_basalt"),   CellSize: 12, SpawnChance: 0.7f,  MinRadius: 2f, MaxRadius: 10f, SizeExponent: 3f,   Rarity: 1.0f)
                    ]),

                // Core: basalt/obsidian ore with rare materials
                new DepthBand(
                    MinDepthPercent: 0.8f,
                    MaxDepthPercent: 1.0f,
                    PrimaryMaterialId: new DefinitionId("mat_basalt"),
                    VeinEntries:
                    [
                        new VeinEntry(new DefinitionId("mat_obsidian_ore"), CellSize: 20, SpawnChance: 0.55f, MinRadius: 1f, MaxRadius: 6f, SizeExponent: 3.5f, Rarity: 4.0f),
                        new VeinEntry(new DefinitionId("mat_gold_ore"),    CellSize: 24, SpawnChance: 0.45f, MinRadius: 1f, MaxRadius: 5f, SizeExponent: 4f,   Rarity: 5.0f)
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
/// Uses a seeded clump model: vein centers are placed on a coarse grid, with
/// clump sizes following an inverse-power distribution (small = common, large = very rare).
/// </summary>
/// <param name="MaterialId">The vein material.</param>
/// <param name="CellSize">Coarse grid cell size in tiles. Controls average spacing between potential vein centers.</param>
/// <param name="SpawnChance">Base probability (0–1) that a vein center spawns in a given cell (before rarity scaling).</param>
/// <param name="MinRadius">Minimum clump radius in tiles (smallest possible vein).</param>
/// <param name="MaxRadius">Maximum clump radius in tiles (largest possible vein, ~500 tiles coverage).</param>
/// <param name="SizeExponent">Power exponent controlling clump size distribution. Higher = large clumps are rarer (3–5 typical).</param>
/// <param name="Rarity">World rarity factor (1 = common, higher = rarer). Scales SpawnChance as SpawnChance / Rarity.</param>
public sealed record VeinEntry(
    DefinitionId MaterialId,
    int CellSize,
    float SpawnChance,
    float MinRadius,
    float MaxRadius,
    float SizeExponent,
    float Rarity = 1.0f);
