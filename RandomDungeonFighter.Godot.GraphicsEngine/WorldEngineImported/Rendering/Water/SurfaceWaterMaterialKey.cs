using MineIT.WorldGeneration.Terrain.Hydrology;

namespace MineIT.Godot.GraphicsEngine.Rendering.Water;

/// <summary>
/// Selects the presentation material for an authoritative surface-water section.
/// Body identity is deliberately excluded: compatible bodies may share a draw call.
/// </summary>
public readonly record struct SurfaceWaterMaterialKey(
    SurfaceWaterBodyKind WaterBodyKind,
    SurfaceLiquidKind LiquidKind);
