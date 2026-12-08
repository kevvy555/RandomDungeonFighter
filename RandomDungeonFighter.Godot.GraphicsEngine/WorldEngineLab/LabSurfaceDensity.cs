using WorldEngine.Spatial;
using WorldEngine.Terrain;
using MineIT.WorldGeneration.Coordinates.Geometry;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

/// <summary>CPU-only adapter for the unedited, visible height triangles.
/// It prevents a coarse steep collider from being replaced by an unrelated
/// procedural height when the first sparse excavation is promoted.</summary>
internal sealed class LabSurfaceDensity(LocalPlanetFrame frame,HeightTriangleDensity triangles)
{
    public static LabSurfaceDensity Create(LabSurfaceBuild surface,LocalPlanetFrame frame,double radius,CancellationToken token)
    {
        var triangles=new HeightTriangleDensity();
        foreach(var chunk in surface.Chunks)
        {
            token.ThrowIfCancellationRequested();
            var source=new LocalPlanetFrame(frame.Anchor.FrameId!,radius,chunk.Centre);
            var points=chunk.Mesh.Vertices.Select(v=>frame.ToLocal(source.ToWorld(
                new Vector3D(v.Position.X,v.Position.Y,v.Position.Z)))).ToArray();
            var indices=chunk.Mesh.Indices;
            for(int i=0;i<indices.Length;i+=3)
            {
                if(i%300==0)token.ThrowIfCancellationRequested();
                triangles.Add(points[indices[i]],points[indices[i+1]],points[indices[i+2]]);
            }
        }
        return new(frame,triangles);
    }

    public double Sample(MetricPosition point,Func<MetricPosition,double> fallback)=>
        triangles.TrySample(frame.ToLocal(point),out double density)?density:fallback(point);
}
