namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>Actual generated samples and placement records, independent of display materials.</summary>
public sealed record LabSurfaceDiagnostics(double MinHeight,double MaxHeight,double WetPercent,
    double MaxWaterDepth,int Trees,int Rocks)
{
    public static LabSurfaceDiagnostics From(IReadOnlyList<LabSurfaceChunk> chunks)
    {
        double min=double.PositiveInfinity,max=double.NegativeInfinity,maxWater=0;
        int samples=0,wet=0,trees=0,rocks=0;
        foreach(var chunk in chunks)
        {
            trees+=chunk.Decoration.Vegetation.Count;rocks+=chunk.Decoration.Rocks.Count;
            foreach(var vertex in chunk.Data.Samples)
            {
                var sample=vertex.SurfaceSample;
                min=Math.Min(min,sample.HeightMeters);max=Math.Max(max,sample.HeightMeters);
                maxWater=Math.Max(maxWater,sample.WaterDepthMeters);
                samples++;if(sample.WaterDepthMeters>0)wet++;
            }
        }
        if(samples==0)throw new InvalidOperationException("Surface contains no generated samples.");
        return new(min,max,100d*wet/samples,maxWater,trees,rocks);
    }
}
