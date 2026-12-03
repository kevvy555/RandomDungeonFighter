using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum SerpentineHeadShape { Rounded,Triangular,Elongated }
public enum SerpentinePupil { Round,Slit }

public sealed record SerpentineHeadSettings
{
    public SerpentineHeadShape Shape {get;init;}=SerpentineHeadShape.Rounded;
    public SerpentinePupil Pupil {get;init;}=SerpentinePupil.Slit;
    public float Length {get;init;}=.5f;
    public float Width {get;init;}=.5f;
    public float Height {get;init;}=.5f;
    public float Snout {get;init;}=.5f;
    public float EyeSize {get;init;}=.5f;
    public float EyeSpacing {get;init;}=.5f;
    public float EyeHeight {get;init;}=.5f;
    public float NostrilSize {get;init;}=.5f;
    public float JawLength {get;init;}=.5f;
    public float JawThickness {get;init;}=.5f;
    public int ToothPairs {get;init;}=6;
    public float ToothLength {get;init;}=.5f;
    public bool Fangs {get;init;}=true;
    public float FangLength {get;init;}=.5f;
    public bool Tongue {get;init;}=true;
    public float TongueLength {get;init;}=.5f;
    public float ForkWidth {get;init;}=.5f;

    public void Validate()
    {
        if(!Enum.IsDefined(Shape)||!Enum.IsDefined(Pupil)||ToothPairs is <0 or >16)
            throw new ArgumentOutOfRangeException(nameof(SerpentineHeadSettings));
        LowerBodyMorphRange.Validate(Length,Width,Height,Snout,EyeSize,EyeSpacing,EyeHeight,NostrilSize,
            JawLength,JawThickness,ToothLength,FangLength,TongueLength,ForkWidth);
    }
}

internal static class SerpentineHeadGenerator
{
    internal static void Add(CreatureAssembly a,SerpentineParameters p,SplineAnatomyMesh loft,int body,int sectors)
    {
        var h=p.Head;var root=loft.Rings[0];var unit=Math.Max(.025f,p.Width);var y=root.Center.Y;
        var length=unit*(.65f+h.Length*.85f)*(h.Shape==SerpentineHeadShape.Elongated?1.3f:1);
        var width=unit*(.42f+h.Width*.4f)*(h.Shape==SerpentineHeadShape.Triangular?1.24f:1);
        var height=p.Height*(.33f+h.Height*.35f);
        var rings=new List<BodyMeshRing>{root};
        for(var i=1;i<=12;i++)
        {
            var t=i/12f;
            var bulge=h.Shape==SerpentineHeadShape.Triangular?MathF.Sin(MathF.PI*MathF.Pow(t,.55f)):MathF.Sin(MathF.PI*t);
            var w=root.Width.Length()*(1-t)+width*(.10f+.85f*bulge)*t+width*.35f*bulge;
            var d=root.Depth.Length()*(1-t)+height*(.12f+.60f*bulge)*t+height*.35f*bulge;
            var tip=1-.6f*MathF.Pow(t,3)*(1-h.Snout);
            rings.Add(new(new(0,y,-length*t),Vector3.UnitX*Math.Max(.001f,w*tip),Vector3.UnitY*Math.Max(.001f,d)));
        }
        var head=BodySectionLoft.Build(rings,sectors,false,true);
        var skull=a.Rigid("Head",head.Mesh,0);
        a.Join(body,Enumerable.Range(0,sectors).ToArray(),skull,head.Start);
        var jaw=a.Bone("Jaw",0,new(0,y-height*.35f,-length*.14f));
        var jawLength=length*(.65f+.30f*h.JawLength);
        var jawHeight=height*(.18f+.24f*h.JawThickness);
        a.Rigid("Jaw",Oval(new(0,y-height*.53f,-jawLength*.48f),new(width*.67f,jawHeight,jawLength*.50f)),jaw);
        AddFace(a,h,new HeadDimensions(unit,y,length,width,height),jaw,jawLength);
    }

    private readonly record struct HeadDimensions(float Unit,float Y,float Length,float Width,float Height);
    private static void AddFace(CreatureAssembly a,SerpentineHeadSettings h,HeadDimensions d,int jaw,float jawLength)
    {
        var eyeRadius=Math.Max(.002f,d.Unit*(.055f+.10f*h.EyeSize));
        foreach(var side in new[]{-1,1})
        {
            var suffix=side<0?"L":"R";
            var eye=new Vector3(side*d.Width*(.50f+.21f*h.EyeSpacing),d.Y+d.Height*(.15f+.42f*h.EyeHeight),-d.Length*.44f);
            a.Rigid("Eye_"+suffix,Oval(eye,new(eyeRadius,eyeRadius,eyeRadius)),0);
            var pupil=eye+Vector3.UnitX*side*eyeRadius*.77f;
            a.Rigid("Pupil_"+suffix,Oval(pupil,new(eyeRadius*.25f,eyeRadius*.65f,
                eyeRadius*(h.Pupil==SerpentinePupil.Slit?.16f:.55f))),0);
            var nose=Math.Max(.0015f,d.Unit*(.018f+.023f*h.NostrilSize));
            a.Rigid("Nostril_"+suffix,Oval(new(side*d.Width*.18f,d.Y+d.Height*.14f,-d.Length*.91f),
                new(nose,nose*.55f,nose)),0);
        }
        var teeth=new AttachmentMeshBatch();var fangs=new AttachmentMeshBatch();
        var toothRadius=Math.Max(.001f,d.Unit*.012f);
        foreach(var side in new[]{-1,1})
        {
            for(var i=0;i<h.ToothPairs;i++)
            {
                var t=(i+1f)/(h.ToothPairs+1);
                var pos=new Vector3(side*d.Width*(.40f-.19f*t),d.Y-d.Height*.34f,-d.Length*(.28f+.58f*t));
                var len=d.Unit*(.045f+.07f*h.ToothLength);
                teeth.Add(CurvedAttachmentMesh.Create(pos,-Vector3.UnitY,Vector3.UnitZ,len,toothRadius,.25f,rows:4,sectors:8),BodySkinWeight.Rigid(0));
                teeth.Add(CurvedAttachmentMesh.Create(pos with {Y=pos.Y-d.Height*.13f},Vector3.UnitY,Vector3.UnitZ,len*.7f,toothRadius,.25f,rows:4,sectors:8),BodySkinWeight.Rigid(jaw));
            }
            if(h.Fangs)
            {
                var pos=new Vector3(side*d.Width*.31f,d.Y-d.Height*.34f,-d.Length*.70f);
                fangs.Add(CurvedAttachmentMesh.Create(pos,-Vector3.UnitY,Vector3.UnitZ,d.Unit*(.15f+.4f*h.FangLength),
                    toothRadius*1.65f,.65f,rows:8,sectors:8),BodySkinWeight.Rigid(0));
            }
        }
        teeth.Append(a,"Teeth");fangs.Append(a,"Fangs");
        if(!h.Tongue)return;
        var tongueRoot=new Vector3(0,d.Y-d.Height*.49f,-jawLength*.75f);
        var bone=a.Bone("Tongue",jaw,tongueRoot);
        var lenTongue=d.Unit*(.35f+.8f*h.TongueLength);
        var r=Math.Max(.001f,d.Unit*.035f);
        a.Rigid("Tongue",Oval(tongueRoot-Vector3.UnitZ*lenTongue*.35f,new(r,r*.4f,lenTongue*.45f)),bone);
        foreach(var side in new[]{-1,1})
        {
            var axis=Vector3.Normalize(new Vector3(side*(.15f+.5f*h.ForkWidth),0,-1));
            a.Rigid("TongueFork_"+(side<0?"L":"R"),CurvedAttachmentMesh.Create(
                tongueRoot-Vector3.UnitZ*lenTongue*.65f,axis,Vector3.UnitY,lenTongue*.5f,r*.62f,.1f,rows:5,sectors:8),bone);
        }
    }

    private static MorphMesh Oval(Vector3 centre,Vector3 size)
    {
        var rings=Enumerable.Range(0,9).Select(i=>
        {
            var t=i/8f;var r=.12f+.88f*MathF.Sin(MathF.PI*t);
            return new BodyMeshRing(centre+Vector3.UnitZ*((t-.5f)*2*size.Z),Vector3.UnitX*(size.X*r),Vector3.UnitY*(size.Y*r));
        }).ToArray();
        return BodySectionLoft.Build(rings,12,true,true).Mesh;
    }
}
