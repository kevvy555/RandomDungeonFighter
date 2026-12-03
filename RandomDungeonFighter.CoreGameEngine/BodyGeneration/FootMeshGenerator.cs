using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct FootMorphParameters(float Length,float Width,float Height,float HeelSize,
    float Arch,float ToeLength,float ToeThickness,float BigToeSize,float ToeSpacing,float ToeTaper)
{
    public static FootMorphParameters Neutral=>new(.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f,.5f);
    public void Validate()=>LowerBodyMorphRange.Validate(Length,Width,Height,HeelSize,Arch,ToeLength,
        ToeThickness,BigToeSize,ToeSpacing,ToeTaper);
}

public sealed record FootDigit(bool IsBigToe,Vector3 Base,Vector3 Tip,int FirstNewVertex,int VertexCount);
public sealed record FootMesh(MorphMesh Mesh,IReadOnlyList<int> Ankle,IReadOnlyList<FootDigit> Digits);

/// <summary>Connected foot and five rigid toes, using the same boundary-loft
/// contract as the hand. Toes share their attachment edges with the forefoot.</summary>
public static class FootMeshGenerator
{
    private const int WidthSteps=20,DepthSteps=4,Rows=18;
    private static readonly (int X,int Y)[] Perimeter=Rectangle(0,WidthSteps).ToArray();
    private static readonly Lazy<int[]> LeftOrder=new(()=>ReferenceOrder(1));
    private static readonly Lazy<int[]> RightOrder=new(()=>ReferenceOrder(-1));

    public static FootMesh Create(LegMesh leg,FootMorphParameters p,HumanoidLimbTopology? topology=null)
    {
        ArgumentNullException.ThrowIfNull(leg);p.Validate();
        var form=topology??HumanoidLimbTopology.Human;form.Validate();
        if(form.Foot==HumanoidFootForm.Hoof)return AlternativeFootMesh.CreateHoof(leg,p,form.Stance);
        var ankle=BodyBoundaryLoft.Boundary(leg.Lower.Mesh,leg.Lower.End);
        if(ankle.Length!=Perimeter.Length)throw new ArgumentException("Unexpected ankle topology.");
        var order=leg.Side>0?LeftOrder.Value:RightOrder.Value;
        var inverse=new int[order.Length];
        for(var i=0;i<order.Length;i++)inverse[order[i]]=i;
        var across=Vector3.UnitX*leg.Side;
        var length=.175f*LowerBodyMorphRange.Scale(p.Length,.27f);
        var width=.101f*LowerBodyMorphRange.Scale(p.Width,.25f);
        var height=.065f*LowerBodyMorphRange.Scale(p.Height,.25f);
        if(form.Foot==HumanoidFootForm.Paw){width*=1.3f;length*=.8f;height*=1.2f;}
        var hock=form.Stance==HumanoidStance.Digitigrade?.17f:0;
        var heel=.045f*LowerBodyMorphRange.Scale(p.HeelSize,.35f);
        Vector3 Point(int x,int y,float t)
        {
            var theta=MathF.PI*.5f*Math.Clamp(t*2,0,1);
            var vertical=new Vector3(0,MathF.Sin(theta),MathF.Cos(theta));
            var z=length*t-heel*MathF.Sin(MathF.PI*MathF.Min(t*2,1));
            var center=leg.Ankle+new Vector3(0,-height*.65f*MathF.Sin(MathF.PI*.5f*Math.Clamp(t*2,0,1))-hock*Math.Clamp(t*2,0,1),z);
            var w=width*(.60f+.40f*MathF.Sin(MathF.PI*.5f*t));
            var h=height*(.85f-.43f*t);
            var q=center+across*((x/(float)WidthSteps-.5f)*w)+vertical*((y/(float)DepthSteps-.5f)*h);
            if(y<DepthSteps/2)
                q.Y+=.017f*MathF.Exp(-MathF.Pow((t-.55f)/.23f,2))*LowerBodyMorphRange.Scale(p.Arch,.85f)*
                    (1-y/2f)*(1-.7f*x/WidthSteps);
            return q;
        }
        var rows=new List<Vector3[]>{ankle};
        for(var r=1;r<=Rows;r++)
        {
            var t=r/(float)Rows;
            // The first ring descends before turning forwards.
            var blend=Math.Clamp(t*5,0,1);
            var shift=new Vector3(0,-height*t*2-hock*Math.Clamp(t*2,0,1),length*t*.25f);
            rows.Add(order.Select((c,i)=>
            {
                var (x,y)=Perimeter[c];
                return Vector3.Lerp(ankle[i]+shift,Point(x,y,t),blend);
            }).ToArray());
        }
        var foot=BodyBoundaryLoft.Build(rows).Mesh;
        var vertices=foot.Vertices.ToList();var indices=foot.Indices.ToList();
        var points=new Dictionary<(int,int),int>();
        for(var i=0;i<Perimeter.Length;i++)points.Add(Perimeter[i],Rows*order.Length+inverse[i]);
        int EndPoint(int x,int y)
        {
            if(points.TryGetValue((x,y),out var index))return index;
            index=vertices.Count;vertices.Add(Point(x,y,1));points.Add((x,y),index);return index;
        }
        var count=form.Foot==HumanoidFootForm.Paw?4:5;
        var digits=new List<FootDigit>(count);
        for(var d=0;d<count;d++)
        {
            var loop=Rectangle(d*WidthSteps/count,(d+1)*WidthSteps/count).Select(v=>EndPoint(v.X,v.Y)).ToArray();
            var size=(.046f-.0045f*d)*LowerBodyMorphRange.Scale(p.ToeLength,.30f);
            if(d==0)size*=LowerBodyMorphRange.Scale(p.BigToeSize,.30f);
            if(form.Foot==HumanoidFootForm.Paw)size*=.7f;
            var radius=width/count*.43f*LowerBodyMorphRange.Scale(p.ToeThickness,.25f);
            if(d==0)radius*=LowerBodyMorphRange.Scale(p.BigToeSize,.18f);
            var direction=Vector3.Normalize(Vector3.UnitZ+across*((d-2)*.055f*LowerBodyMorphRange.Scale(p.ToeSpacing,.85f)));
            AppendToe(loop,direction,size,radius,d==0);
        }
        return new(new MorphMesh(vertices,indices),Array.AsReadOnly(Enumerable.Range(0,ankle.Length).ToArray()),digits.AsReadOnly());

        void AppendToe(int[] loop,Vector3 direction,float size,float radius,bool big)
        {
            var socket=loop.Select(i=>vertices[i]).ToArray();
            var origin=BodyBoundaryLoft.Center(socket);
            var rings=new List<Vector3[]>{socket};
            for(var r=1;r<=10;r++)
            {
                var t=r/10f;
                var taper=(1-(.12f+.30f*p.ToeTaper)*t)*MathF.Sqrt(MathF.Max(.04f,1-MathF.Pow(t,12)));
                var ellipse=BodyBoundaryLoft.Ellipse(socket,origin+direction*(size*t),
                    Vector3.UnitZ,direction,radius*taper,radius*taper*.80f);
                for(var j=0;j<ellipse.Length;j++)ellipse[j]=Vector3.Lerp(socket[j]+direction*(size*t),
                    ellipse[j],Math.Clamp(t*4,0,1));
                rings.Add(ellipse);
            }
            var mesh=BodyBoundaryLoft.Build(rings,true).Mesh;
            var first=vertices.Count;
            vertices.AddRange(mesh.Vertices.Skip(loop.Length));
            foreach(var i in mesh.Indices)indices.Add(i<loop.Length?loop[i]:first+i-loop.Length);
            digits.Add(new(big,origin,origin+direction*size,first,vertices.Count-first));
        }
    }

    private static IEnumerable<(int X,int Y)> Rectangle(int lo,int hi)
    {
        for(var x=lo;x<hi;x++)yield return (x,0);
        for(var y=0;y<DepthSteps;y++)yield return (hi,y);
        for(var x=hi;x>lo;x--)yield return (x,DepthSteps);
        for(var y=DepthSteps;y>0;y--)yield return (lo,y);
    }

    private static int[] ReferenceOrder(int side)
    {
        var pelvis=PelvisMeshGenerator.Create(TorsoMeshGenerator.Create(true),PelvisMorphParameters.Neutral);
        var leg=LegMeshGenerator.Create(pelvis,side,LegMorphParameters.Neutral);
        var ankle=BodyBoundaryLoft.Boundary(leg.Lower.Mesh,leg.Lower.End);
        var radial=Perimeter.Select(p=>Vector3.Normalize(new Vector3(side*(p.X/(float)WidthSteps-.5f),0,
            p.Y/(float)DepthSteps-.5f))).ToArray();
        var directions=ankle.Select(v=>Vector3.Normalize(v-leg.Ankle)).ToArray();
        var best=float.PositiveInfinity;var result=Array.Empty<int>();
        foreach(var sign in new[]{-1,1})
        for(var shift=0;shift<radial.Length;shift++)
        {
            var order=Enumerable.Range(0,radial.Length).Select(i=>(shift+i*sign+radial.Length)%radial.Length).ToArray();
            var score=order.Select((j,i)=>Vector3.DistanceSquared(radial[j],directions[i])).Sum();
            if(score>=best)continue;
            best=score;result=order;
        }
        return result;
    }
}
