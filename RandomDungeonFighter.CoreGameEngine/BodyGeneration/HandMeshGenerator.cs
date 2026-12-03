using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct HandMorphParameters(float PalmLength,float PalmWidth,float PalmThickness,
    float FingerLength,float FingerThickness,float ThumbSize)
{
    public static HandMorphParameters Neutral=>new(.5f,.5f,.5f,.5f,.5f,.5f);
    public void Validate()
    {
        if(new[]{PalmLength,PalmWidth,PalmThickness,FingerLength,FingerThickness,ThumbSize}
            .Any(v=>!float.IsFinite(v)||v<0||v>1))
            throw new ArgumentOutOfRangeException(nameof(HandMorphParameters));
    }
}

public sealed record HandDigit(bool IsThumb,Vector3 Base,Vector3 Tip);
public sealed record HandMesh(MorphMesh Mesh,IReadOnlyList<int> Wrist,IReadOnlyList<HandDigit> Digits)
{
    public IReadOnlyList<int> DigitTips {get;init;}=[];
}

/// <summary>One connected hand surface, with four tapered fingers and one
/// opposed thumb. All digits are part of the rigid hand; no finger joints,
/// nails or independently modelled knuckles.</summary>
public static class HandMeshGenerator
{
    private const int WidthSteps=12,DepthSteps=4,Rows=12;
    private const int ThumbStart=4,ThumbEnd=8;
    private static readonly (int X,int Z)[] Perimeter=Rectangle(0,WidthSteps).ToArray();
    // Fix the cyclic perimeter correspondence to the neutral reference per side.
    // A morph must never rotate the index identities of hand/follicle triangles.
    private static readonly Lazy<int[]> LeftOrder=new(()=>ReferenceOrder(1));
    private static readonly Lazy<int[]> RightOrder=new(()=>ReferenceOrder(-1));

    public static HandMesh Create(ArmMesh arm,HandMorphParameters p,int digits=5)
    {
        ArgumentNullException.ThrowIfNull(arm);p.Validate();
        if(digits is <3 or >5)throw new ArgumentOutOfRangeException(nameof(digits));
        var wrist=BodyBoundaryLoft.Boundary(arm.Forearm.Mesh,arm.Forearm.End);
        if(wrist.Length!=Perimeter.Length)throw new ArgumentException("Unexpected wrist topology.");
        var axis=arm.Axis;
        var across=Vector3.Normalize(Vector3.Cross(axis,Vector3.UnitZ))*arm.Side;
        var depth=Vector3.UnitZ;
        var length=.096f*Scale(p.PalmLength,.23f);
        var width=.087f*Scale(p.PalmWidth,.23f);
        var thickness=.030f*Scale(p.PalmThickness,.25f);
        var order=arm.Side>0?LeftOrder.Value:RightOrder.Value;
        var inverse=new int[order.Length];
        for(var i=0;i<order.Length;i++)inverse[order[i]]=i;
        Vector3 Point(int x,int z,float t)
        {
            var widthScale=.86f+.14f*MathF.Sin(MathF.PI*t);
            var depthScale=1-.35f*t;
            return arm.Wrist+axis*(length*t)
                +across*((x/(float)WidthSteps-.5f)*width*widthScale)
                +depth*((z/(float)DepthSteps-.5f)*thickness*depthScale);
        }

        var rows=new List<Vector3[]>{wrist};
        for(var r=1;r<=Rows;r++)
        {
            var t=r/(float)Rows;
            var blend=Math.Clamp(t*3,0,1);
            rows.Add(order.Select((c,i)=>
            {
                var (x,z)=Perimeter[c];
                return Vector3.Lerp(wrist[i]+axis*(length*t),Point(x,z,t),blend);
            }).ToArray());
        }
        var palm=BodyBoundaryLoft.Build(rows).Mesh;
        var vertices=palm.Vertices.ToList();
        var indices=new List<int>();
        int At(int row,int canonical)=>row*order.Length+inverse[canonical];
        int SidePoint(int row,int z)=>At(row,Array.IndexOf(Perimeter,(WidthSteps,z)));
        for(var r=0;r<Rows;r++)
        for(var i=0;i<order.Length;i++)
        {
            var a=Perimeter[order[i]];var b=Perimeter[order[(i+1)%order.Length]];
            if(r>=ThumbStart&&r<ThumbEnd&&a.X==WidthSteps&&b.X==WidthSteps)continue;
            var start=(r*order.Length+i)*6;
            for(var j=0;j<6;j++)indices.Add(palm.Indices[start+j]);
        }

        var generatedDigits=new List<HandDigit>(digits);
        var tips=new List<int>(digits);
        var endPoints=new Dictionary<(int,int),int>();
        for(var i=0;i<Perimeter.Length;i++)endPoints.Add(Perimeter[i],At(Rows,i));
        int EndPoint(int x,int z)
        {
            if(endPoints.TryGetValue((x,z),out var existing))return existing;
            var id=vertices.Count;vertices.Add(Point(x,z,1));endPoints.Add((x,z),id);return id;
        }

        var lengths=new[]{.056f,.072f,.078f,.068f};
        for(var digit=0;digit<digits-1;digit++)
        {
            var lo=digit*WidthSteps/(digits-1);var hi=(digit+1)*WidthSteps/(digits-1);
            var loop=Rectangle(lo,hi).Select(v=>EndPoint(v.X,v.Z)).ToArray();
            var size=lengths[digit*3/Math.Max(1,digits-2)]*Scale(p.FingerLength,.25f);
            var radius=Math.Min(width*.86f/(digits-1)*.43f,.009f*Scale(p.FingerThickness,.25f)*4/(digits-1));
            AppendDigit(loop,axis,size,radius,false);
        }
        var thumb=new List<int>();
        for(var z=0;z<DepthSteps;z++)thumb.Add(SidePoint(ThumbStart,z));
        for(var r=ThumbStart;r<ThumbEnd;r++)thumb.Add(SidePoint(r,DepthSteps));
        for(var z=DepthSteps;z>0;z--)thumb.Add(SidePoint(ThumbEnd,z));
        for(var r=ThumbEnd;r>ThumbStart;r--)thumb.Add(SidePoint(r,0));
        AppendDigit(thumb.ToArray(),Vector3.Normalize(across*.82f+axis*.57f),
            .051f*Scale(p.ThumbSize,.28f),.010f*Scale(p.ThumbSize,.22f),true);

        var used=indices.ToHashSet();
        var remap=new int[vertices.Count];var compact=new List<Vector3>(used.Count);
        for(var i=0;i<vertices.Count;i++)
        {
            if(!used.Contains(i))continue;
            remap[i]=compact.Count;compact.Add(vertices[i]);
        }
        return new HandMesh(new MorphMesh(compact,indices.Select(i=>remap[i])),
            Array.AsReadOnly(Enumerable.Range(0,wrist.Length).Select(i=>remap[i]).ToArray()),
            generatedDigits.AsReadOnly()) {DigitTips=Array.AsReadOnly(tips.Select(i=>remap[i]).ToArray())};

        void AppendDigit(int[] loop,Vector3 direction,float size,float radius,bool isThumb)
        {
            var socket=loop.Select(i=>vertices[i]).ToArray();
            var origin=BodyBoundaryLoft.Center(socket);
            var outward=isThumb?across:axis;
            var rings=new List<Vector3[]>{socket};
            for(var r=1;r<=10;r++)
            {
                var t=r/10f;
                var taper=(1-.24f*t)*MathF.Sqrt(MathF.Max(.03f,1-MathF.Pow(t,12)));
                var ellipse=BodyBoundaryLoft.Ellipse(socket,origin+direction*(size*t),
                    outward,direction,radius*taper,radius*taper*.88f);
                var blend=Math.Clamp(t*4,0,1);
                for(var j=0;j<ellipse.Length;j++)
                    ellipse[j]=Vector3.Lerp(socket[j]+direction*(size*t),ellipse[j],blend);
                rings.Add(ellipse);
            }
            var mesh=BodyBoundaryLoft.Build(rings,true).Mesh;
            var first=vertices.Count;
            vertices.AddRange(mesh.Vertices.Skip(loop.Length));
            foreach(var i in mesh.Indices)
                indices.Add(i<loop.Length?loop[i]:first+i-loop.Length);
            tips.Add(vertices.Count-1);
            generatedDigits.Add(new HandDigit(isThumb,origin,origin+direction*size));
        }
    }

    private static IEnumerable<(int X,int Z)> Rectangle(int lo,int hi)
    {
        for(var x=lo;x<hi;x++)yield return (x,0);
        for(var z=0;z<DepthSteps;z++)yield return (hi,z);
        for(var x=hi;x>lo;x--)yield return (x,DepthSteps);
        for(var z=DepthSteps;z>0;z--)yield return (lo,z);
    }

    private static int[] ReferenceOrder(int side)
    {
        var arm=ArmMeshGenerator.Create(TorsoMeshGenerator.Create(),side,ArmMorphParameters.Neutral);
        var wrist=BodyBoundaryLoft.Boundary(arm.Forearm.Mesh,arm.Forearm.End);
        var across=Vector3.Normalize(Vector3.Cross(arm.Axis,Vector3.UnitZ))*side;
        return MatchPerimeter(wrist,arm.Wrist,across,Vector3.UnitZ);
    }

    private static int[] MatchPerimeter(Vector3[] wrist,Vector3 center,Vector3 across,Vector3 depth)
    {
        var radial=Perimeter.Select(p=>Vector3.Normalize(across*(p.X/(float)WidthSteps-.5f)
            +depth*(p.Z/(float)DepthSteps-.5f))).ToArray();
        var directions=wrist.Select(v=>Vector3.Normalize(v-center)).ToArray();
        var best=float.PositiveInfinity;var result=Array.Empty<int>();
        foreach(var sign in new[]{-1,1})
        for(var shift=0;shift<radial.Length;shift++)
        {
            var order=Enumerable.Range(0,radial.Length)
                .Select(i=>(shift+i*sign+radial.Length)%radial.Length).ToArray();
            var score=order.Select((j,i)=>Vector3.DistanceSquared(radial[j],directions[i])).Sum();
            if(score>=best)continue;
            best=score;result=order;
        }
        return result;
    }

    private static float Scale(float value,float range)=>1+(value-.5f)*2*range;
}
