namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

/// <summary>Named preset editing over the existing storage document. Persist the
/// returned candidate before publishing it; an unsuccessful write changes nothing.</summary>
public static class DungeonPresetLibrary
{
    public static DungeonPresetsDocument Edit(DungeonPresetsDocument current,DungeonGenerationPreset preset,bool replace)
    {
        ArgumentNullException.ThrowIfNull(current);ArgumentNullException.ThrowIfNull(preset);
        var name=preset.Name?.Trim()??string.Empty;
        if(name.Length==0)throw new ArgumentException("Preset name is required.");
        var next=Copy(current);
        var index=next.Presets.FindIndex(p=>string.Equals(p.Name,name,StringComparison.OrdinalIgnoreCase));
        if(replace&&index<0)throw new InvalidOperationException("Preset no longer exists.");
        if(!replace&&index>=0)throw new InvalidOperationException("Preset name already exists.");
        preset.Name=name;
        if(index>=0)next.Presets[index]=preset;else next.Presets.Add(preset);
        return next;
    }
    public static DungeonPresetsDocument Delete(DungeonPresetsDocument current,string name)
    {
        var next=Copy(current);
        if(next.Presets.RemoveAll(p=>string.Equals(p.Name,name,StringComparison.OrdinalIgnoreCase))==0)
            throw new InvalidOperationException("Preset no longer exists.");
        return next;
    }
    public static DungeonPresetsDocument Copy(DungeonPresetsDocument current)
    {
        ArgumentNullException.ThrowIfNull(current);
        if(current.Presets is null||current.Presets.Any(p=>p is null||string.IsNullOrWhiteSpace(p.Name))||
            current.Presets.Select(p=>p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=current.Presets.Count)
            throw new InvalidDataException("Preset library contains invalid or duplicate names.");
        return new DungeonPresetsDocument{Presets=current.Presets.ToList()};
    }
}
