using System.Diagnostics;
using System.Globalization;
using System.Text;
using WorldEngine.Generation;
using WorldEngine.Geology;
using WorldEngine.Spatial;

namespace RandomDungeonFighter.Godot.GraphicsEngine.WorldEngineLab;

public partial class WorldLabView
{
    private WorldLaboratorySession? _geologyReportSession;
    private string _geologyReport="";
    private bool _geologicalColours;
    public event Action<GeologySection>? GeologySectionReady;
    public void SetGeologicalColours(bool enabled){_geologicalColours=enabled;_materials?.SetGeologicalColours(enabled);}
    private MetricPosition GeologyFocus()=>ManualFlight&&_flight is not null?_flight.Motion.Position:ActorFrame().ToWorld(Physical(_character?.Position??_focus));
    public void ShowGeologySection(double width,double depth)
    {
        if(!CanInspectGeology)return;
        var session=_session!;var focus=GeologyFocus();
        Start("Sampling original geological section...",token=>new(session,null,null,GeologySection:GeologySection.Build(
            session.Geology,focus,session.World.Planet.RadiusMeters,width,depth,token,
            (done,total)=>_progress.Report("Sampling geological columns",done,total))));
    }
    public bool CanInspectGeology=>!Busy&&(!FlightActive||ManualFlight)&&_session is not null&&_surface is not null&&
        _mode is "Surface" or "Excavation" or "Sparse excavation";
    public string GeologyReport=>ReferenceEquals(_session,_geologyReportSession)&&_geologyReport.Length>0?
        _geologyReport:"Generate a surface, then inspect the current character or camera focus.";
    public void InspectGeology(double originalDepth)
    {
        if(!CanInspectGeology)return;
        var session=_session!;
        try
        {
            var watch=Stopwatch.StartNew();
            var position=GeologyFocus();
            var column=session.Geology.Column(position);
            var depth=Math.Clamp(originalDepth,0,column.MaximumDepthMetres);
            var sample=column.SampleAtDepth(depth);
            var address=PlanetCoordinates.ToSurface(position,session.World.Planet.RadiusMeters);
            var c=column.Context;var d=column.Deformation;
            var b=new StringBuilder();
            void Line(string text)=>b.AppendLine(text);
            Line($"Planet {session.World.Planet.DisplayName} | geology v{GeologySeed.Version}");
            Line(FormattableString.Invariant($"{address.FaceId} U {address.U:F8} V {address.V:F8}"));
            Line(FormattableString.Invariant($"Original elevation {column.OriginalSurfaceElevation:F2} m | crust proxy {column.CrustThicknessMetres:F0} m"));
            Line($"Surface province {c.SurfaceProvince} | plate {c.PlateId} ({c.Crust?.ToString()??"unknown"})");
            Line($"Nearest formation {c.NearestFormation?.ToString()??"none"}");
            Line(FormattableString.Invariant($"Compression {c.Compression:F2} | extension {c.Extension:F2} | shear {c.Shear:F2} | magma {c.Magmatism:F2}"));
            Line(FormattableString.Invariant($"Fold {d.FoldMetres:F2} m | fault {d.FaultMetres:F2} m | uplift {d.UpliftMetres:F2} m"));
            Line(FormattableString.Invariant($"Sample {depth:F2} m below original surface | {sample.Band}"));
            Line($"{sample.Kind}: {sample.Material??"none"} | {sample.LayerId??"-"}");
            Line("Original column (depth intervals, metres):");
            foreach(var layer in column.Layers)
                Line(FormattableString.Invariant($"{column.OriginalSurfaceElevation-layer.TopElevation:F2} - {column.OriginalSurfaceElevation-layer.BottomElevation:F2}: {layer.Material} ({layer.Name})"));
            Line(FormattableString.Invariant($"Query {watch.Elapsed.TotalMilliseconds:F2} ms | no deposit generation"));
            _geologyReportSession=session;_geologyReport=b.ToString();
        }
        catch(Exception error)
        {
            _geologyReportSession=session;_geologyReport="Geology query failed: "+error.Message;
            Publish("Lab error: "+_geologyReport);
        }
    }
}
