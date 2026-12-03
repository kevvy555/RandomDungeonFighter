using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct ArachnidLegMorph(float Length,float Thickness,float Spread,float Rise,
    float Coxa,float Trochanter,float Femur,float Patella,float Tibia,float Metatarsus,float Tarsus)
{
    public static ArachnidLegMorph Neutral=>new(.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f);
    public void Validate()=>LowerBodyMorphRange.Validate(Length,Thickness,Spread,Rise,Coxa,Trochanter,Femur,Patella,Tibia,Metatarsus,Tarsus);
    public float[] Proportions=>[Coxa,Trochanter,Femur,Patella,Tibia,Metatarsus,Tarsus];
}

public sealed record ArticulatedAppendage(IReadOnlyList<Vector3> Pivots,IReadOnlyList<BodySectionMesh> Segments);

/// <summary>Reusable joint chain loft; exact neighboring rings and shared
/// skin boundaries, no independent closed caps inside the chain.</summary>
public static class ArticulatedAppendageGenerator
{
    public static ArticulatedAppendage Create(Vector3[] socket,Vector3 socketAxis,
        IReadOnlyList<Vector3> points,IReadOnlyList<float> radii)
    {
        if(points.Count<2||radii.Count!=points.Count)throw new ArgumentException("Invalid appendage chain.");
        var rings=new List<Vector3[]>{socket};
        for(var i=1;i<points.Count;i++)
        {
            var direction=Vector3.Normalize(points[i]-points[i-1]);
            if(i+1<points.Count)direction=Vector3.Normalize(direction+Vector3.Normalize(points[i+1]-points[i]));
            rings.Add(BodyBoundaryLoft.Ellipse(socket,points[i],socketAxis,direction,radii[i],radii[i]*.88f));
        }
        var sections=new List<BodySectionMesh>();
        for(var i=0;i<points.Count-1;i++)
        {
            var start=rings[i];var end=rings[i+1];
            var middle=start.Zip(end,(a,b)=>Vector3.Lerp(a,b,.5f)).ToArray();
            sections.Add(BodyBoundaryLoft.Build(new[]{start,middle,end},i==points.Count-2));
        }
        return new(points.ToArray(),sections.AsReadOnly());
    }
}

public static class ArachnidLegMeshGenerator
{
    public static IReadOnlyList<string> SegmentNames {get;}=Array.AsReadOnly(
        new[]{"Coxa","Trochanter","Femur","Patella","Tibia","Metatarsus","Tarsus"});

    public static ArticulatedAppendage Create(ArachnidBodyMesh body,ArachnidLegSocket socket,int pairs,ArachnidLegMorph p)
    {
        p.Validate();
        if(pairs<2||socket.Pair<0||socket.Pair>=pairs||socket.Side is not (-1 or 1))
            throw new ArgumentException("Invalid walking leg socket.");
        var fan=(socket.Pair/(float)(pairs-1)-.5f)*1.65f*LowerBodyMorphRange.Scale(p.Spread,.40f);
        var radial=Vector3.Normalize(new Vector3(socket.Side*MathF.Cos(fan),0,MathF.Sin(fan)));
        var length=LowerBodyMorphRange.Scale(p.Length,.48f);
        var rise=LowerBodyMorphRange.Scale(p.Rise,.35f);
        var proportions=p.Proportions;
        float L(int i,float neutral)=>neutral*length*LowerBodyMorphRange.Scale(proportions[i],.40f);
        var points=new List<Vector3>{socket.Pivot};
        void Next(int i,float distance,float vertical)
            =>points.Add(points[^1]+radial*L(i,distance)+Vector3.UnitY*vertical*LowerBodyMorphRange.Scale(proportions[i],.28f));
        Next(0,.065f,.005f);
        Next(1,.055f,.055f*rise);
        Next(2,.24f,.25f*rise);
        Next(3,.055f,-.025f);
        Next(4,.21f,-.26f*rise);
        Next(5,.16f,-.32f*rise);
        Next(6,.09f,-.13f*rise);
        // Normalize the descending chain to a common ground height without
        // discarding independent segment morphology.
        var descent=points[4].Y-points[^1].Y;
        for(var i=5;i<points.Count;i++)
        {
            var t=(points[4].Y-points[i].Y)/descent;
            points[i]=points[i] with {Y=points[4].Y*(1-t)+.025f*t};
        }
        var width=LowerBodyMorphRange.Scale(p.Thickness,.48f);
        var radii=new[]{.024f,.021f,.027f,.030f,.022f,.018f,.013f,.006f}.Select(v=>v*width).ToArray();
        return ArticulatedAppendageGenerator.Create(BodyBoundaryLoft.Boundary(body.Carapace,socket.Boundary),
            Vector3.UnitX*socket.Side,points,radii);
    }
}
