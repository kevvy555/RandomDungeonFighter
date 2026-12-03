using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

/// <summary>Compose optional anatomy onto the final morphed/displaced rest
/// surface. Rigid features inherit existing skin weights and are batched by
/// feature family; only articulated tails introduce a bone chain.</summary>
public static class HumanoidAttachmentGenerator
{
    public static CreatureGeometry Append(CreatureGeometry source,HumanoidAttachments settings,int seed,
        HumanoidAnatomy anatomy)
    {
        ArgumentNullException.ThrowIfNull(source);ArgumentNullException.ThrowIfNull(settings);
        settings.Validate();anatomy.Validate();
        if(settings==HumanoidAttachments.None&&anatomy.Left.Foot!=HumanoidFootForm.Clawed&&
            anatomy.Right.Foot!=HumanoidFootForm.Clawed)return source;
        var a=new CreatureAssembly();a.Bones.AddRange(source.Skeleton.Bones);
        a.Sections.AddRange(source.Sections);a.Seams.AddRange(source.Seams);
        var horns=new AttachmentMeshBatch();var claws=new AttachmentMeshBatch();
        var fangs=new AttachmentMeshBatch();var tusks=new AttachmentMeshBatch();
        foreach(var side in new[]{1,-1})
        {
            AddHorn(source,horns,side,side>0?settings.LeftHorn:settings.RightHorn);
            var claw=side>0?settings.LeftClaws:settings.RightClaws;
            var form=side>0?anatomy.Left.Foot:anatomy.Right.Foot;
            AddClaws(source,claws,side,claw,form==HumanoidFootForm.Clawed);
            AddMouth(source,fangs,side,side>0?settings.LeftFangs:settings.RightFangs,false);
            AddMouth(source,tusks,side,side>0?settings.LeftTusks:settings.RightTusks,true);
        }
        horns.Append(a,"Horns");claws.Append(a,"Claws");fangs.Append(a,"Fangs");tusks.Append(a,"Tusks");
        AddTail(source,a,settings.Tail);
        SurfaceDetailAttachments.Append(source,a,settings.Spikes,settings.Plates,seed);
        return a.Build();
    }

    private static void AddHorn(CreatureGeometry source,AttachmentMeshBatch batch,int side,HornSettings horn)
    {
        var p=horn.Shape;if(!p.Enabled)return;
        var head=source.Sections.Single(s=>s.Name=="Head");
        var anchor=Find(head,new(side*.78f,.76f,-.20f)).Resolve(source);
        var axis=Vector3.Normalize(new Vector3(side*.8f,.65f,-.12f));
        var bend=Vector3.Normalize(new Vector3(side*.2f,-.9f,.35f));
        var angle=horn.Form switch
        {
            HornForm.Straight=>p.Curvature*.35f,
            HornForm.Swept=>.65f+1.15f*p.Curvature,
            HornForm.Ram=>2.8f+1.9f*p.Curvature,
            HornForm.Spiral=>3.4f+1.6f*p.Curvature,
            _=>throw new ArgumentOutOfRangeException(nameof(horn))
        };
        var length=.13f+.43f*p.Length;var radius=.018f+.045f*p.Thickness;
        batch.Add(CurvedAttachmentMesh.Create(anchor.Position-axis*radius*.25f,axis,bend,length,radius,angle,
            p.Ridge,horn.Form==HornForm.Spiral?side*.75f:0),anchor.Weight);
    }

    private static void AddClaws(CreatureGeometry source,AttachmentMeshBatch batch,int side,
        CurvedAttachmentSettings p,bool footClawed)
    {
        var prefix=side>0?"Left":"Right";
        foreach(var name in new[]{prefix+"Hand",prefix+"Foot"})
        {
            var foot=name.EndsWith("Foot",StringComparison.Ordinal);
            if(!p.Enabled&&!(foot&&footClawed))continue;
            var part=source.Sections.Single(s=>s.Name==name);
            var bone=(int)(foot?(side>0?BodyBoneId.LeftFoot:BodyBoneId.RightFoot):
                (side>0?BodyBoneId.LeftHand:BodyBoneId.RightHand));
            foreach(var index in part.DigitTips)
            {
                var anchor=new SurfaceAttachmentAnchor(name,index).Resolve(source);
                var axis=Vector3.Normalize(anchor.Position-source.Skeleton.Bones[bone].Pivot);
                var bend=foot?-Vector3.UnitY:Vector3.UnitZ;
                if(MathF.Abs(Vector3.Dot(axis,bend))>.96f)bend=Vector3.UnitX*side;
                var length=.014f+.10f*p.Length;var radius=.004f+.013f*p.Thickness;
                batch.Add(CurvedAttachmentMesh.Create(anchor.Position-axis*radius*.3f,axis,bend,length,radius,
                    .15f+1.55f*p.Curvature,p.Ridge*.25f,rows:12,sectors:12),anchor.Weight);
            }
        }
    }

    private static void AddMouth(CreatureGeometry source,AttachmentMeshBatch batch,int side,
        CurvedAttachmentSettings p,bool tusk)
    {
        if(!p.Enabled)return;
        var head=source.Sections.Single(s=>s.Name=="Head");
        var anchor=Find(head,new(side*(tusk?.48f:.23f),tusk?-.60f:-.35f,.94f)).Resolve(source);
        var axis=Vector3.Normalize(new Vector3(side*.12f,tusk?.85f:-.85f,.5f));
        var bend=Vector3.Normalize(new Vector3(-side*.32f,tusk?.2f:-.2f,1));
        var length=.018f+.14f*p.Length;var radius=.005f+.019f*p.Thickness;
        batch.Add(CurvedAttachmentMesh.Create(anchor.Position-axis*radius*.4f,axis,bend,length,radius,
            .1f+1.25f*p.Curvature,p.Ridge*.2f,rows:16,sectors:12),anchor.Weight);
    }

    private static void AddTail(CreatureGeometry source,CreatureAssembly a,TailSettings p)
    {
        if(!p.Enabled)return;
        var pelvis=source.Sections.Single(s=>s.Name=="Pelvis");
        var anchor=Find(pelvis,new(0,-.16f,-1)).Resolve(source);
        var axis=-Vector3.UnitZ;var length=.25f+1.05f*p.Length;
        var radius=.025f+.07f*p.Thickness;var start=anchor.Position-axis*radius*.25f;
        var points=Enumerable.Range(0,p.Segments+1).Select(i=>
        {
            var t=i/(float)p.Segments;
            return start+axis*(length*t)+Vector3.UnitY*(length*(p.Bend-.5f)*.7f*t*t);
        }).ToArray();
        var radii=Enumerable.Range(0,points.Length).Select(i=>radius*(.06f+.94f*(1-i/(float)p.Segments))).ToArray();
        var socket=Enumerable.Range(0,16).Select(i=>start+radius*(
            Vector3.UnitX*MathF.Cos(MathF.Tau*i/16)+Vector3.UnitY*MathF.Sin(MathF.Tau*i/16))).ToArray();
        var chain=ArticulatedAppendageGenerator.Create(socket,axis,points,radii);
        var names=Enumerable.Range(1,p.Segments).Select(i=>i.ToString("D2",System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        a.Append("Tail",chain,names,anchor.Weight.Influences[0].BoneIndex,rootWeight:anchor.Weight);
    }

    private static SurfaceAttachmentAnchor Find(IndexedBodySection part,Vector3 normalised)
    {
        var min=part.Mesh.Vertices.Aggregate(Vector3.Min);var max=part.Mesh.Vertices.Aggregate(Vector3.Max);
        var target=(min+max)*.5f+(max-min)*.5f*normalised;
        return SurfaceAttachmentAnchor.Nearest(part,target);
    }
}
