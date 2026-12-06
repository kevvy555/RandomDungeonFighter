using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Expandable, aligned local lattice for one edited region. Integer cell offsets
/// are independent of the floating render origin and physical 1024 m coordinate segments.
/// Cut 2 uses one contiguous resident cube per planet, not an unbounded sparse world.</summary>
public readonly record struct ExcavationExtent(int X,int Y,int Z,int Cells,double Spacing)
{
    public const int TileCells=16;
    public const int MaximumCells=128;
    public Vector3D Min=>new(X*Spacing,Y*Spacing,Z*Spacing);
    public double Size=>Cells*Spacing;
    public static ExcavationExtent Initial(int cells,double spacing)
    {
        if(cells<8||cells>64||!double.IsFinite(spacing)||spacing<=0)throw new ArgumentOutOfRangeException();
        return new(-cells/2,-cells/2,-cells/2,cells,spacing);
    }

    public ExcavationExtent Include(LocalPlanetFrame frame,IReadOnlyList<Excavation> edits)
    {
        double spacing=Spacing;
        int loX=X,loY=Y,loZ=Z,hiX=X+Cells,hiY=Y+Cells,hiZ=Z+Cells;
        foreach(var edit in edits)
        {
            edit.Validate();
            var p=frame.ToLocal(edit.Centre);
            Expand(p.X,edit.ProjectedRadius(frame.East),ref loX,ref hiX);
            Expand(p.Y,edit.ProjectedRadius(frame.Up),ref loY,ref hiY);
            Expand(p.Z,edit.ProjectedRadius(frame.North),ref loZ,ref hiZ);
            void Expand(double value,double bound,ref int lo,ref int hi)
            {
                var min=checked((int)Math.Floor((value-bound)/spacing)-1);
                var max=checked((int)Math.Ceiling((value+bound)/spacing)+1);
                if(min<lo)lo=checked(lo-(int)Math.Ceiling((lo-(double)min)/TileCells)*TileCells);
                if(max>hi)hi=checked(hi+(int)Math.Ceiling((max-(double)hi)/TileCells)*TileCells);
            }
        }
        int size=Math.Max(hiX-loX,Math.Max(hiY-loY,hiZ-loZ));
        if(size>MaximumCells)throw new InvalidOperationException("Excavation exceeds the resident laboratory extent; reduce spacing or start another region in a later cut.");
        return new(loX,loY,loZ,size,Spacing);
    }
}
