using System.Text.Json;
using MineIT.Content.Json;
using MineIT.SubstanceSystem;
using MineIT.SubstanceSystem.Content;

namespace WorldEngine.Generation;

/// <summary>Isolated lab composition of the original substance service and content.</summary>
public static class LabSubstanceLoader
{
    private sealed record Thresholds(double FuelThreshold=.3,double RefinementThreshold=.9,double PlasmaThresholdCelsius=10000);

    public static ISubstanceSystem Load(string contentRoot,string tuningRoot)
    {
        var loaded=new JsonSubstanceDefinitionSource().Load(new SubstanceContentLoadOptions(contentRoot));
        var errors=loaded.Issues.Where(i=>i.Severity==SubstanceContentIssueSeverity.Error).ToArray();
        if(errors.Length>0)throw new InvalidDataException(string.Join(Environment.NewLine,errors.Select(i=>i.Message)));
        var path=Path.Combine(tuningRoot,"substances.json");
        var tuning=JsonSerializer.Deserialize<Thresholds>(File.ReadAllText(path),
            new JsonSerializerOptions {PropertyNameCaseInsensitive=true})
            ??throw new InvalidDataException("Missing substance tuning.");
        return new MineIT.SubstanceSystem.SubstanceSystem(loaded.Catalog,
            fuelThreshold:tuning.FuelThreshold,refinementThreshold:tuning.RefinementThreshold,
            plasmaThresholdCelsius:tuning.PlasmaThresholdCelsius);
    }
}
