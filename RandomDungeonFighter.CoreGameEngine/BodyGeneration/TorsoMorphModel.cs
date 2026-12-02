using System.Numerics;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public enum TorsoMorph
{
    Height,Width,Depth,
    ShoulderWidth,ShoulderHeight,ShoulderSlope,ShoulderMass,
    ChestWidth,ChestDepth,ChestSize,ChestDefinition,
    RibCageWidth,RibCageHeight,RibCageDepth,
    AbdomenSize,AbdomenProtrusion,AbdomenDefinition,
    WaistWidth,WaistDepth,PelvisWidth,
    BackWidth,BackDefinition,BackCurvature,
    MuscleMass,MuscleDefinition,BodyFat
}

/// <summary>Fixed-topology additive targets in the existing POC morph engine.
/// Neutral is exactly the reference torso; all socket indices remain stable.
/// Slider values are in [0,1], with .5 neutral.</summary>
public sealed class TorsoMorphModel
{
    private readonly IReadOnlyDictionary<TorsoMorph,(MorphTarget Low,MorphTarget High)> _targets;
    public TorsoMesh Source {get;}

    public TorsoMorphModel(TorsoMesh? source=null)
    {
        Source=source??TorsoMeshGenerator.Create();
        _targets=Enum.GetValues<TorsoMorph>().ToDictionary(m=>m,m=>
        {
            var offsets=Source.Mesh.Vertices.Select((p,i)=>new VertexDelta(i,Offset(m,p)))
                .Where(d=>d.Offset!=Vector3.Zero).ToArray();
            return (new MorphTarget(m+"Low",offsets.Select(d=>new VertexDelta(d.Index,-d.Offset))),
                new MorphTarget(m+"High",offsets));
        });
    }

    public TorsoMesh Generate(IReadOnlyDictionary<TorsoMorph,float> values)
    {
        ArgumentNullException.ThrowIfNull(values);
        foreach(var (m,v) in values)
            if(!_targets.ContainsKey(m)||!float.IsFinite(v)||v<0||v>1)
                throw new ArgumentOutOfRangeException(nameof(values));
        var active=new List<(MorphTarget Target,float Weight)>();
        // Enumerate the canonical order, not caller dictionary insertion order.
        foreach(var m in Enum.GetValues<TorsoMorph>())
        {
            var signed=2*(values.GetValueOrDefault(m,.5f)-.5f);
            if(signed==0)continue;
            var target=_targets[m];
            active.Add((signed<0?target.Low:target.High,MathF.Abs(signed)));
        }
        var mesh=Source.Mesh;
        var vertices=MorphTarget.Blend(mesh,active);
        return Source with {Mesh=new MorphMesh(vertices,mesh.Indices,mesh.Uvs)};
    }

    private static Vector3 Offset(TorsoMorph morph,Vector3 p)
    {
        var t=Math.Clamp(p.Y/.60f,0,1);
        var shoulder=Region(t,.80f,.20f);
        var chest=Region(t,.71f,.21f);
        var ribs=Region(t,.57f,.23f);
        var abdomen=Region(t,.39f,.26f);
        var waist=Region(t,.29f,.19f);
        var pelvis=Region(t,.10f,.19f);
        var lateral=Math.Clamp(MathF.Abs(p.X)/.22f,0,1);
        var front=Math.Clamp(p.Z/.07f,0,1);
        var back=Math.Clamp(-p.Z/.07f,0,1);
        var pec=chest*front*Region(MathF.Abs(p.X),.10f,.10f);
        var abs=abdomen*front*Region(MathF.Abs(p.X),.045f,.07f);
        var absBands=.5f+.5f*MathF.Cos((t-.32f)*MathF.Tau/.12f);
        var backMuscle=chest*back*Region(MathF.Abs(p.X),.11f,.11f);
        Vector3 X(float n)=>new(p.X*n,0,0);
        Vector3 Y(float n)=>new(0,n,0);
        Vector3 Z(float n)=>new(0,0,p.Z*n);
        Vector3 Surface(float n)=>new(p.X*n,0,p.Z*n);
        return morph switch
        {
            TorsoMorph.Height=>Y(p.Y*.18f),
            TorsoMorph.Width=>X(.13f),
            TorsoMorph.Depth=>Z(.13f),
            TorsoMorph.ShoulderWidth=>X(.16f*shoulder),
            TorsoMorph.ShoulderHeight=>Y(.018f*shoulder*lateral),
            TorsoMorph.ShoulderSlope=>Y(-.014f*shoulder*lateral*lateral),
            TorsoMorph.ShoulderMass=>Surface(.09f*shoulder*lateral),
            TorsoMorph.ChestWidth=>X(.11f*chest),
            TorsoMorph.ChestDepth=>Z(.11f*chest),
            TorsoMorph.ChestSize=>new Vector3(0,0,.018f*pec),
            TorsoMorph.ChestDefinition=>new Vector3(0,0,.008f*pec),
            TorsoMorph.RibCageWidth=>X(.10f*ribs),
            TorsoMorph.RibCageHeight=>Y(.013f*ribs*(t-.57f)/.23f),
            TorsoMorph.RibCageDepth=>Z(.10f*ribs),
            TorsoMorph.AbdomenSize=>Surface(.13f*abdomen),
            TorsoMorph.AbdomenProtrusion=>new Vector3(0,0,.025f*abdomen*front),
            TorsoMorph.AbdomenDefinition=>new Vector3(0,0,.008f*abs*absBands),
            TorsoMorph.WaistWidth=>X(.17f*waist),
            TorsoMorph.WaistDepth=>Z(.15f*waist),
            TorsoMorph.PelvisWidth=>X(.15f*pelvis),
            TorsoMorph.BackWidth=>X(.10f*chest*back),
            TorsoMorph.BackDefinition=>new Vector3(0,0,-.009f*backMuscle),
            TorsoMorph.BackCurvature=>new Vector3(0,0,-.015f*ribs*back),
            TorsoMorph.MuscleMass=>Surface(.075f*(shoulder+chest)*.5f),
            TorsoMorph.MuscleDefinition=>new Vector3(0,0,.006f*(pec+abs*absBands-backMuscle)),
            TorsoMorph.BodyFat=>Surface(.09f*(abdomen+waist+pelvis)*.5f)+new Vector3(0,0,.012f*abdomen*front),
            _=>throw new ArgumentOutOfRangeException(nameof(morph))
        };
    }

    private static float Region(float value,float center,float radius)
    {
        var x=Math.Clamp(1-MathF.Abs(value-center)/radius,0,1);
        return x*x*(3-2*x);
    }
}
