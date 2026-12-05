
namespace MineIT.WorldGeneration.Terrain.Hydrology;

public readonly record struct SurfaceLiquidState(SurfaceLiquidKind Kind, SurfaceLiquidPhase Phase)
{
    public static SurfaceLiquidState None => new(SurfaceLiquidKind.None, SurfaceLiquidPhase.None);
}
