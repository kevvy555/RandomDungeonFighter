using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Spatial;

namespace WorldEngine.Terrain;

/// <summary>Residency limits are per active neighbourhood, never a cap on retained edits.
/// Never silently omit an edited chunk inside the protected radius.</summary>
public static class BodyVolumeResidency
{
    public static IReadOnlyList<BodyVolumeChunk> Select(BodyVolumeEditIndex index,MetricPosition centre,double radius,int budget)
    {
        if(centre.FrameId!=index.PlanetId||!double.IsFinite(radius)||radius<=0||budget<1)throw new ArgumentException("Invalid body residency request.");
        double Distance(BodyVolumeChunk key)
        {
            var d=centre.RelativeTo(key.Origin);
            static double Axis(double v)=>v<0?-v:v>BodyVolumeChunk.Metres?v-BodyVolumeChunk.Metres:0;
            return new Vector3D(Axis(d.X),Axis(d.Y),Axis(d.Z)).LengthSquared();
        }
        var keys=index.Keys.Select(k=>(Key:k,Distance:Distance(k))).Where(k=>k.Distance<=radius*radius)
            .OrderBy(k=>k.Distance).ThenBy(k=>k.Key.X).ThenBy(k=>k.Key.Y).ThenBy(k=>k.Key.Z).Select(k=>k.Key).ToArray();
        if(keys.Length>budget)throw new InvalidOperationException($"Edited neighbourhood needs {keys.Length} chunks; residency budget is {budget}. Reduce residency radius or raise the lab budget.");
        return keys;
    }
}
