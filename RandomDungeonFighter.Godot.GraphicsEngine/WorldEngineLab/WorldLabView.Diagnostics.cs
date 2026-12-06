using Godot;
using WorldEngine.Diagnostics;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public partial class WorldLabView
{
    private LabJourneyCapture? _journey;
    private JourneyReport? _lastJourney;
    private double _memoryInterval;
    private long _workingSet;
    public bool JourneyRecording=>_journey is not null;
    public bool CanExportJourney=>_lastJourney is not null&&!Busy;
    public long ProcessWorkingSetBytes=>_workingSet;
    public JourneyResidency CurrentResidency=>new(_surface?.Chunks.Count??0,
        _sparseVolume?.Chunks.Count??((_volume?.Patch.VolumeChunks?.Count??0)+(_volume?.Patch.ShellChunks?.Count??0)),
        (_volume?.Grid.BaseBytes??0)+(_session?.DensityTiles.Bytes??0),(_session?.MeshTiles.Bytes??0)+(_sparseVolume?.CacheBytes??0),
        _session?.Ledger.RetainedEdits??0);
    public void StartJourneyCapture()
    {
        if(_journey is not null)return;
        _journey=new();MarkJourney("Capture started");
    }
    public void FinishJourneyCapture()
    {
        if(_journey is null)return;
        MarkJourney("Capture finished");_lastJourney=_journey.Finish("WorldEngine laboratory journey");_journey=null;
        Publish("Journey capture ready to export.");
    }
    public void ExportJourney()
    {
        if(_lastJourney is null)return;
        try
        {
            var path=ProjectSettings.GlobalizePath("user://world-journey-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss")+".json");
            LabJourneyCapture.Export(_lastJourney,path);Publish("Journey exported: "+path);
        }
        catch(Exception error){Publish("Lab error: Journey export failed: "+error.Message);}
    }
    public void ExportJourneyTo(string path)
    {
        if(_lastJourney is null)throw new InvalidOperationException("No completed journey.");
        LabJourneyCapture.Export(_lastJourney,path);
    }
    public void MarkJourney(string stage)=>_journey?.Mark(stage,ActivePlanetId,_flight?.Motion.Position.FrameId??ActivePlanetId,
        FlightEpoch,GC.GetTotalMemory(false),_workingSet,CurrentResidency);
    private void ObserveJourney(double delta)
    {
        _memoryInterval+=delta;
        if(_memoryInterval>=.5)
        {
            _memoryInterval=0;
            using var process=System.Diagnostics.Process.GetCurrentProcess();_workingSet=process.WorkingSet64;
        }
        _journey?.Observe(delta,GC.GetTotalMemory(false),_workingSet);
    }
}
