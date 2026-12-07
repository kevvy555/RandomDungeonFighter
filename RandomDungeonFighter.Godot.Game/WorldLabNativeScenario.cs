using Godot;
using System.Diagnostics;
using System.Text.Json;
using MineIT.WorldGeneration.Coordinates.Geometry;
using WorldEngine.Terrain;
using RandomDungeonFighter.Godot.Game.Application;
using RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;
using RandomDungeonFighter.Godot.UI.WorldEngineLab;

namespace RandomDungeonFighter.Godot.Game;

/// <summary>Explicit standalone native scenario. No production game service or save store.
/// Uses the same viewport, controller, colliders, edit commands and flight state machine as the lab.</summary>
public partial class WorldLabNativeScenario : Node
{
    private WorldLabView _lab=null!;
    private CompactLabPage _page=null!;
    private string _output="";
    private bool _cut3,_monitorFlight,_monitorMining;
    private readonly List<string> _checkpoints=[];
    public override async void _Ready()
    {
        try
        {
            var path=System.Environment.GetEnvironmentVariable("RDF_WORLD_LAB_EVIDENCE");
            if(string.IsNullOrWhiteSpace(path)||!Path.IsPathFullyQualified(path))
                throw new InvalidOperationException("Set RDF_WORLD_LAB_EVIDENCE to an absolute evidence directory.");
            _output=path;Directory.CreateDirectory(_output);
            _page=(CompactLabPage)WorldGenerationLabRoute.Create(()=>GetTree().Quit(2));
            AddChild(_page);_lab=Find<WorldLabView>(_page);
            _lab.StartJourneyCapture();
            _cut3=OS.GetCmdlineUserArgs().Contains("--cut3");
            await RunJourney();
            Finish(true,null);
        }
        catch(Exception error){GD.PushError(error.ToString());Finish(false,error.ToString());}
    }
    private async Task RunJourney()
    {
        _lab.Generate(1729,true,500_000);
        await Until(()=>_page.LoadingVisible&&_page.LoadingStage.Length>0,"generation overlay");
        await Until(()=>_lab.HasWorld&&!_lab.Busy,"initial planet");
        await Until(()=>!_page.LoadingVisible,"overlay hidden");
        var before=_lab.ViewMode;_lab.PlanetGlobe();_lab.CancelLoading();
        await Until(()=>!_lab.Busy&&!_page.LoadingVisible,"cancelled overview");
        Check(_lab.ViewMode==before,"cancellation retains original surface");
        var a=_lab.ActivePlanetId;
        var b=_lab.FlightDestinations.FirstOrDefault(p=>p.Id!=a&&p.Name.Contains("Barren",StringComparison.OrdinalIgnoreCase));
        if(string.IsNullOrWhiteSpace(b.Id))b=_lab.FlightDestinations.First(p=>p.Id!=a);
        if(_cut3)await SparseCarveAndWalk();else await CarveAndWalk("planet-a");
        var ids=_lab.ActiveEditIds.ToArray();var revision=_lab.ActiveEditRevision;
        Check(ids.Length>0,"A edits committed");
        await MoveTo(new(0,18),"leave cave A");
        _lab.SpawnShip();await Until(()=>_lab.HasShip,"deploy");
        await BoardAndFly(b.Id);
        Check(_lab.ActivePlanetId==b.Id,"arrived B");
        Check(_lab.ActiveEditIds.Count==0,"B isolated edits");
        _lab.DisembarkShip();await Until(()=>_lab.HasCharacter&&_lab.CharacterGrounded,"exit B");
        if(!_cut3){_lab.Excavation(32,1);await Until(()=>_lab.CanEdit&&_lab.NativeTerrainJoined,"B volume");}
        _lab.TestDungeon();await Until(()=>!_lab.Busy&&_lab.ActiveEditRevision>0,"B excavation");
        var bIds=_lab.ActiveEditIds.ToArray();
        Check(!ids.Intersect(bIds).Any(),"A/B independent operations");
        if(_cut3)Check(_lab.SparseActive&&_lab.SparseResidentChunks<=256,"B sparse residency budget");
        Capture("planet-b");
        await MoveToShip();
        await BoardAndFly(a);
        Check(_lab.ActivePlanetId==a,"returned A");
        Check(_lab.ActiveEditRevision==revision&&_lab.ActiveEditIds.SequenceEqual(ids),"A original operations and revision restored");
        Check(_lab.NativeTerrainJoined,"A native excavation restored");
        _lab.DisembarkShip();await Until(()=>_lab.HasCharacter&&_lab.CharacterGrounded,"return disembark");
        await MoveTo(new(0,18),"return cave approach");
        await MoveTo(new(0,-12),"return cave traversal");
        Check(_lab.CharacterPosition is {Y:<-2},"returned cave remains physically traversable");
        Capture("returned-a");
    }

    private async Task SparseCarveAndWalk()
    {
        _lab.SpawnCharacterNear(new(0,18));await Until(()=>_lab.HasCharacter&&_lab.CharacterGrounded,"spawn on unedited terrain");
        var p=_lab.CharacterPosition!.Value;var revision=_lab.ActiveEditRevision;
        _lab.InspectGeology(25);
        var geology=_lab.GeologyReport;
        Check(geology.Contains("geology v1")&&geology.Contains("Original column"),"original geological column query");
        var miningClock=Stopwatch.StartNew();_monitorMining=true;
        _lab.AimCharacterAt(p+new Vector3(0,-1,-2));_lab.SetMiningRadius(1);_lab.MineAhead();
        await Until(()=>!_lab.Busy&&_lab.ActiveEditRevision>revision&&_lab.SparseActive,"first click publishes sparse edit");
        _monitorMining=false;miningClock.Stop();
        _lab.MarkJourney($"First click wall time {miningClock.Elapsed.TotalMilliseconds:F0} ms");
        Check(_lab.LastSparseNativeReused>0,"first click retained original native surface nodes");
        Check(_lab.LastSparseNativeStaged>0,"first click published affected native parts");
        _lab.MarkJourney($"Sparse native staged {_lab.LastSparseNativeStaged}, reused {_lab.LastSparseNativeReused}, wall {_lab.LastSparseWallMilliseconds:F0} ms");
        Capture("first-click");
        _lab.TestDungeon();await Until(()=>!_lab.Busy&&_lab.ActiveEditRevision>revision+1,"sparse cave");
        Check(_lab.LastSparseNativeReused>0,"expanded excavation retained unchanged native parts");
        await MoveTo(new(0,-12),"walk sparse cave");
        Check(_lab.CharacterPosition is {Y:<-2},"sparse collider supports underground actor");
        // Extend from the actual chamber with overlapping brushes and walk through.
        // No legacy patch and no fixed extent expansion. The test fails rather than
        // reporting success when any native seam/collision or residency request fails.
        var start=_lab.CharacterPosition!.Value;
        _lab.SetMiningRadius(3);
        for(int i=1;i<=45;i++)
        {
            await Until(()=>!_lab.Busy,"resident neighbourhood ready");
            var next=start+new Vector3(0,0,-3*i);
            revision=_lab.ActiveEditRevision;
            _lab.Edit(EditKind.Remove,BrushKind.Sphere,new Vector3D(next.X,next.Y+1,next.Z),3);
            await Until(()=>!_lab.Busy&&_lab.ActiveEditRevision>revision,"extend tunnel "+i);
            await MoveTo(new(next.X,next.Z),"traverse tunnel "+i);
            Check(_lab.SparseResidentChunks<=256,"resident budget "+i);
        }
        Check((_lab.CharacterPosition!.Value-start).Length()>128,"travel beyond old patch limit");
        await MoveTo(new(start.X,start.Z),"return through sparse tunnel");
        await MoveTo(new(0,18),"leave sparse cave");
        Capture("sparse-a");
    }

    private async Task CarveAndWalk(string label)
    {
        _lab.Excavation(32,1);await Until(()=>_lab.CanEdit&&_lab.NativeTerrainJoined,"native volume");
        _lab.TestDungeon();await Until(()=>!_lab.Busy&&_lab.ActiveEditRevision>0,"carve");
        _lab.SetWireframe(true);Check(_lab.WireframeEnabled&&_lab.WireframeMeshCount>0,"wireframe geometry");
        Capture("wireframe");_lab.SetWireframe(false);
        Check(_lab.WireframeMeshCount==0,"normal graphics restored");
        _lab.SpawnCharacterNear(new(0,18));await Until(()=>_lab.HasCharacter&&_lab.CharacterGrounded,"spawn");
        _lab.RequestJump();await Until(()=>!_lab.CharacterGrounded,"jump");await Until(()=>_lab.CharacterGrounded,"land from jump");
        await MoveTo(new(0,-12),"walk ramp into chamber");
        Check(_lab.CharacterPosition is {Y:<-2},"underground collider supports actor");
        var revision=_lab.ActiveEditRevision;
        var p=_lab.CharacterPosition!.Value;
        _lab.AimCharacterAt(new(-5,p.Y+.65f,p.Z));_lab.SetMiningRadius(2);_lab.MineAhead();
        await Until(()=>!_lab.Busy&&_lab.ActiveEditRevision>revision,"ray mining changed committed geometry");
        Check(_lab.CharacterGrounded,"actor grounded after mining");
        Capture(label);
    }

    private async Task BoardAndFly(string destination)
    {
        _lab.BoardShip();await Until(()=>_lab.CanLaunch,"board");
        var epoch=_lab.FlightEpoch;_monitorFlight=_cut3;_lab.LaunchShip();await Until(()=>_lab.CanCruise,"atmosphere to system");
        Check(_lab.FlightEpoch>epoch,"ascent advances simulation");
        _lab.TravelTo(destination);
        await Until(()=>_lab.FlightPhase=="Cruise","cruise started");
        Capture("cruise");
        await Until(()=>_lab.FlightPhase=="Approach"||_lab.FlightPhase=="Descent","destination approach");
        Capture("approach");
        await Until(()=>_lab.CanDisembark&&_lab.ActivePlanetId==destination,"landed destination");
        Check(_lab.FlightEpoch>epoch,"cruise and landing advance simulation");
        _monitorFlight=false;
    }
    private async Task MoveToShip()
    {
        var p=_lab.ShipLocalPosition??throw new InvalidOperationException("Landed ship position unavailable.");
        await MoveTo(new(p.X,p.Z),"walk to landed ship");
    }
    private async Task MoveTo(Vector2 target,string label)
    {
        _lab.MoveCharacterToward(target);
        await Until(()=>_lab.CharacterPosition is { } p&&new Vector2(p.X,p.Z).DistanceTo(target)<.45f&&_lab.CharacterGrounded,label,TimeSpan.FromSeconds(45));
        _lab.MoveCharacterToward(null);
    }

    private async Task Until(Func<bool> predicate,string label,TimeSpan? timeout=null)
    {
        var clock=Stopwatch.StartNew();var limit=timeout??TimeSpan.FromMinutes(15);
        while(!predicate())
        {
            if(_monitorFlight&&(_page.LoadingVisible||_lab.ModalLoading))throw new InvalidOperationException("Modal loading during flight: "+label);
            if(_monitorMining&&(_page.LoadingVisible||_lab.ModalLoading))throw new InvalidOperationException("Modal loading during character mining: "+label);
            if(_lab.StatusText.StartsWith("Lab error:",StringComparison.Ordinal))
                throw new InvalidOperationException(label+": "+_lab.StatusText);
            if(clock.Elapsed>limit)throw new TimeoutException(label+": "+_lab.StatusText+" | "+_lab.FlightDiagnostics);
            await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
        }
        _checkpoints.Add(label);_lab.MarkJourney(label);GD.Print("RDF_WORLD_LAB: "+label);
    }
    private void Check(bool passed,string label)
    {
        if(!passed)throw new InvalidOperationException(label);
        _checkpoints.Add(label);_lab.MarkJourney(label);
    }
    private void Capture(string name)
    {
        if(DisplayServer.GetName()=="headless")return;
        var image=GetViewport().GetTexture().GetImage();
        if(image.SavePng(Path.Combine(_output,name+".png"))!=Error.Ok)GD.PushWarning("Screenshot unavailable: "+name);
    }
    private void Finish(bool passed,string? error)
    {
        try
        {
            if(_lab is not null){_lab.FinishJourneyCapture();if(!string.IsNullOrWhiteSpace(_output))_lab.ExportJourneyTo(Path.Combine(_output,"journey.json"));}
            if(!string.IsNullOrWhiteSpace(_output))File.WriteAllText(Path.Combine(_output,"result.json"),
                JsonSerializer.Serialize(new {passed,error,checkpoints=_checkpoints},new JsonSerializerOptions{WriteIndented=true}));
        }
        catch(Exception evidenceError){GD.PushError(evidenceError.ToString());passed=false;}
        GD.Print(passed?"RDF_WORLD_LAB_PASS":"RDF_WORLD_LAB_FAIL");GetTree().Quit(passed?0:1);
    }
    private static T Find<T>(Node root) where T:Node
    {
        if(root is T found)return found;
        foreach(var child in root.GetChildren()){var result=FindOrNull<T>(child);if(result is not null)return result;}
        throw new InvalidOperationException("Native lab control not found: "+typeof(T).Name);
    }
    private static T? FindOrNull<T>(Node root) where T:Node
    {
        if(root is T found)return found;
        foreach(var child in root.GetChildren()){var result=FindOrNull<T>(child);if(result is not null)return result;}
        return null;
    }
}
