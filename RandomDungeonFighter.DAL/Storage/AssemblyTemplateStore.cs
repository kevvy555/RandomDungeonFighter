using System.Text.Json;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Items.Utilities;

namespace RandomDungeonFighter.DAL.Storage;

/// <summary>Persistent design snapshots, never inventory item grants.</summary>
public sealed class AssemblyTemplateStore(string filePath)
{
    private static readonly JsonSerializerOptions Options=new(){WriteIndented=true};
    public IReadOnlyList<AssemblyTemplateEntry> Read()
    {
        if(!File.Exists(filePath))return [];
        var entries=JsonSerializer.Deserialize<List<AssemblyTemplateEntry>>(File.ReadAllText(filePath),Options)
            ??throw new InvalidDataException("Template library is invalid.");
        if(entries.Any(x=>string.IsNullOrWhiteSpace(x.Name)||x.Design is null)||
           entries.Select(x=>x.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=entries.Count)
            throw new InvalidDataException("Template library contains invalid or duplicate names.");
        return entries.OrderBy(x=>x.Name,StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public void Save(string name,ItemInstance design,bool replace=false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(design);
        name=name.Trim();
        if(!design.Parts.ContainsKey(design.RootPartId))throw new InvalidOperationException("Design has no root part.");
        var entries=Read().ToList();
        var index=entries.FindIndex(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase));
        if(index>=0&&!replace)throw new InvalidOperationException("A template with this name exists.");
        var dto=design.ToDto();dto.Name=name;dto.OwnerCharacterId=null;
        var entry=new AssemblyTemplateEntry(name,DateTime.UtcNow,dto);
        if(index>=0)entries[index]=entry;else entries.Add(entry);
        Write(entries);
    }

    public void Delete(string name)
    {
        var entries=Read().ToList();
        if(entries.RemoveAll(x=>x.Name.Equals(name,StringComparison.OrdinalIgnoreCase))==0)
            throw new InvalidOperationException("Template no longer exists.");
        Write(entries);
    }

    private void Write(List<AssemblyTemplateEntry> entries)
        =>AtomicFileWriter.WriteAllTextAtomic(filePath,JsonSerializer.Serialize(entries,Options));
}

public sealed record AssemblyTemplateEntry(string Name,DateTime CreatedUtc,ItemDto Design)
{
    public ItemInstance CreatePreview()
    {
        var item=Design.ToDomain();item.Name=Name;item.OwnerCharacterId=null;return item;
    }
}
