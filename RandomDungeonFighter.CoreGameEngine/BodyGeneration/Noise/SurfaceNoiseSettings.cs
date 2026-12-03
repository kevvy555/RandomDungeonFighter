namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

/// <summary>Section names are the stable region identities within each body
/// plan. "*" selects all compatible skin sections; named layers add to it.</summary>
public sealed record SurfaceNoiseLayer(string Region,SurfaceNoiseFieldSettings Field,
    float AmplitudeMetres=.012f,bool Enabled=true)
{
    public void Validate()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(Region);Field.Validate();
        if(!float.IsFinite(AmplitudeMetres)||AmplitudeMetres<0||AmplitudeMetres>.10f)
            throw new ArgumentOutOfRangeException(nameof(AmplitudeMetres));
    }

    public bool Matches(string section)=>Region=="*"||string.Equals(Region,section,StringComparison.Ordinal);
}

public sealed class SurfaceNoiseSettings
{
    public bool Enabled {get;}
    public bool ProtectJoints {get;}
    public IReadOnlyList<SurfaceNoiseLayer> Layers {get;}
    public static SurfaceNoiseSettings Disabled {get;}=new(false,[]);

    public SurfaceNoiseSettings(bool enabled,IEnumerable<SurfaceNoiseLayer> layers,bool protectJoints=true)
    {
        ArgumentNullException.ThrowIfNull(layers);
        var values=layers.ToArray();
        if(values.Length>16||values.Any(l=>l is null))throw new ArgumentException("At most sixteen surface layers are supported.");
        foreach(var layer in values)layer.Validate();
        Enabled=enabled;ProtectJoints=protectJoints;Layers=Array.AsReadOnly(values);
    }

    public bool Active=>Enabled&&Layers.Any(l=>l.Enabled&&l.AmplitudeMetres>0);
}
