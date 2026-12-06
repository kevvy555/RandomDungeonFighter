using MineIT.WorldGeneration.Coordinates.Geometry;

namespace WorldEngine.Terrain;

public interface IDensityLattice
{
    int Cells {get;}
    double Spacing {get;}
    int Index(int x,int y,int z);
    Vector3D Position(int x,int y,int z);
}
