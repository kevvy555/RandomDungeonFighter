using Godot;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Hair;
using N=System.Numerics.Vector3;

namespace RandomDungeonFighter.Godot.GraphicsEngine.BodyGeneration;

/// <summary>Isolated repeated-head rendering harness. Same head meshes and camera
/// for baseline and hairy measurements; no campaign state. Reports frame wall
/// timing, actual viewport draw calls/primitives and CPU preparation/submission.</summary>
public sealed class HairCrowdPreview
{
    public SubViewportContainer Root {get;}=new(){Stretch=true,CustomMinimumSize=new Vector2(360,300),
        SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
    private readonly SubViewport _viewport=new(){OwnWorld3D=true,Size=new Vector2I(960,540),
        RenderTargetUpdateMode=SubViewport.UpdateMode.WhenVisible};
    private readonly Node3D _world=new();
    private readonly Node3D _crowd=new();
    private readonly Camera3D _camera=new(){Current=true,Fov=45};
    private readonly HairMeshAdapter _adapter=new();
    private readonly List<(MeshInstance3D Mesh,HairCards Cards)> _hair=new();
    private readonly StandardMaterial3D _skin=new(){AlbedoColor=new Color(.65f,.69f,.73f),Roughness=.85f};
    private bool _running;
    public HairCrowdPreview()
    {
        Root.AddChild(_viewport);_viewport.AddChild(_world);_world.AddChild(_crowd);_world.AddChild(_camera);
        _world.AddChild(new DirectionalLight3D{RotationDegrees=new Vector3(-35,-30,0),LightEnergy=1.5f});
        _world.AddChild(new WorldEnvironment{Environment=new global::Godot.Environment{
            BackgroundMode=global::Godot.Environment.BGMode.Color,BackgroundColor=new Color(.08f,.1f,.13f),
            AmbientLightSource=global::Godot.Environment.AmbientSource.Color,AmbientLightColor=Colors.White,AmbientLightEnergy=.55f}});
    }
    public void Clear()
    {
        if(_running)throw new InvalidOperationException("Finish the current benchmark first.");
        foreach(var child in _crowd.GetChildren()){_crowd.RemoveChild(child);child.QueueFree();}
        _hair.Clear();
    }
    public string Prepare(int count,int seed,HairDetail detail,HairSettings template)
    {
        if(count is not(1 or 10 or 50 or 100 or 200))throw new ArgumentOutOfRangeException(nameof(count));
        if(_running)throw new InvalidOperationException("Finish the current benchmark first.");
        Clear();
        var timer=System.Diagnostics.Stopwatch.StartNew();
        var model=new HeadMorphModel(OvalHeadGenerator.Create(32,40),HeadLandmarks.Default);
        var sampler=new HairFollicles(model.Source);
        var columns=(int)Math.Ceiling(Math.Sqrt(count*1.6));
        var rows=(int)Math.Ceiling(count/(double)columns);
        int triangles=0;
        for(var i=0;i<count;i++)
        {
            var p=HeadParameters.FromSeed(unchecked(seed+i));
            var vertices=model.Blend(p);
            var head=new Node3D{Position=new Vector3((i%columns-(columns-1)*.5f)*2.8f,((rows-1)*.5f-i/columns)*2.8f,0),Scale=Vector3.One*p.Scale};
            _crowd.AddChild(head);
            head.AddChild(new MeshInstance3D{Mesh=HeadMeshAdapter.Direct(model,p),MaterialOverride=_skin,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            var settings=new HairSettings(template.Regions,unchecked(seed+i),template.Thickness,template.Curl,template.Stiffness,
                template.Direction,template.Clumping,template.Variation,template.Colour);
            var roots=sampler.Generate(model.Landmarks,settings,detail);
            if(roots.Length==0)continue;
            var cards=new HairCards(model.Basis,vertices,roots,settings,detail);
            var data=cards.Build();triangles+=data.TriangleCount;
            var hair=new MeshInstance3D{Mesh=_adapter.Upload(data),MaterialOverride=_adapter.Material,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
            head.AddChild(hair);_hair.Add((hair,cards));
        }
        var aspect=Math.Clamp(_viewport.Size.X/(float)Math.Max(1,_viewport.Size.Y),.5f,1.25f);
        var extent=Math.Max(rows*2.8f,columns*2.8f/aspect);
        _camera.Position=new Vector3(0,0,Math.Max(5,extent*.5f/MathF.Tan(Mathf.DegToRad(_camera.Fov*.5f))+3));
        return $"{count} unique heads | {_hair.Count} hair meshes | {triangles:N0} hair triangles\nPreparation + upload: {timer.Elapsed.TotalMilliseconds:F1} ms";
    }
    public void SetHairVisible(bool visible){foreach(var h in _hair)h.Mesh.Visible=visible;}

    public async Task<string> Compare(bool motion)
    {
        if(_running)throw new InvalidOperationException("Benchmark already running.");
        if(!Root.IsInsideTree()||!Root.IsVisibleInTree())throw new InvalidOperationException("Show the crowd preview first.");
        _running=true;
        try
        {
            var baseline=await Measure(false,false);
            var hairy=await Measure(true,motion);
            if(baseline.Calls<=0||baseline.Primitives<=0||(_hair.Count>0&&hairy.Primitives<=baseline.Primitives))
                throw new InvalidOperationException("Crowd benchmark did not render the expected visible geometry.");
            return $"No hair: {baseline.Frame:F2} ms/frame | {baseline.Calls:F0} draws | {baseline.Primitives:F0} primitives\n"+
                $"Hair: {hairy.Frame:F2} ms/frame | {hairy.Calls:F0} draws | {hairy.Primitives:F0} primitives\n"+
                $"Frame delta: {hairy.Frame-baseline.Frame:+0.00;-0.00;0.00} ms | motion + mesh upload: {hairy.Submit:F2} ms/frame\n"+
                "Wall time includes rendering/pacing; not isolated GPU time. Head-only scene.";
        }
        finally{_running=false;if(GodotObject.IsInstanceValid(Root)&&Root.IsInsideTree())SetHairVisible(true);}
    }

    private async Task<(double Frame,double Calls,double Primitives,double Submit)> Measure(bool visible,bool motion)
    {
        SetHairVisible(visible);
        double frames=0,draws=0,primitives=0,submit=0;
        for(var i=0;i<36;i++)
        {
            if(!GodotObject.IsInstanceValid(Root)||!Root.IsInsideTree()||!Root.IsVisibleInTree())
                throw new InvalidOperationException("Crowd preview was closed.");
            var timer=System.Diagnostics.Stopwatch.StartNew();
            if(motion)
            {
                var work=System.Diagnostics.Stopwatch.StartNew();
                // At most five heads, twenty guides each. Select once by distance
                // order in this fixed grid, not per-strand simulation.
                foreach(var h in _hair.OrderBy(h=>h.Mesh.GlobalPosition.DistanceSquaredTo(_camera.Position)).Take(5))
                {
                    h.Cards.Step(1f/30,new N(MathF.Sin(i*.18f)*2,-2.5f,.2f));
                    h.Mesh.Mesh=_adapter.Upload(h.Cards.Build());
                }
                if(i>=6)submit+=work.Elapsed.TotalMilliseconds;
            }
            await Root.ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
            if(!GodotObject.IsInstanceValid(Root)||!Root.IsInsideTree()||!Root.IsVisibleInTree())
                throw new InvalidOperationException("Crowd preview was closed.");
            if(i<6)continue;
            frames+=timer.Elapsed.TotalMilliseconds;
            draws+=_viewport.GetRenderInfo(Viewport.RenderInfoType.Visible,Viewport.RenderInfo.DrawCallsInFrame);
            primitives+=_viewport.GetRenderInfo(Viewport.RenderInfoType.Visible,Viewport.RenderInfo.PrimitivesInFrame);
        }
        return(frames/30,draws/30,primitives/30,submit/30);
    }
}
