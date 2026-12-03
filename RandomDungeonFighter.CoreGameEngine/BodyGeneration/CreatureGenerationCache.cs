using System.Text.Json;

namespace RandomDungeonFighter.CoreGameEngine.BodyGeneration;

public readonly record struct CreatureCacheMetrics(int Entries,long Vertices,long Hits,long Misses);

/// <summary>Small owner-local LRU for immutable generated CPU geometry.
/// No Godot resources, global mutable state or unbounded per-seed retention.</summary>
public sealed class CreatureGenerationCache<T> where T:class
{
    private readonly int _capacity;
    private readonly long _vertexBudget;
    private readonly Func<T,long> _size;
    private readonly Dictionary<string,LinkedListNode<Entry>> _entries=new(StringComparer.Ordinal);
    private readonly LinkedList<Entry> _lru=new();
    private long _vertices,_hits,_misses;
    private sealed record Entry(string Key,T Value,long Vertices);

    public CreatureGenerationCache(Func<T,long> size,int capacity=8,long vertexBudget=600_000)
    {
        ArgumentNullException.ThrowIfNull(size);
        if(capacity<1||capacity>256||vertexBudget<1)throw new ArgumentOutOfRangeException(nameof(capacity));
        _size=size;_capacity=capacity;_vertexBudget=vertexBudget;
    }

    public CreatureCacheMetrics Metrics=>new(_entries.Count,_vertices,_hits,_misses);
    public T GetOrCreate(string key,Func<T> create)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);ArgumentNullException.ThrowIfNull(create);
        if(_entries.TryGetValue(key,out var node))
        {
            _hits++;_lru.Remove(node);_lru.AddFirst(node);return node.Value.Value;
        }
        _misses++;
        var value=create()??throw new InvalidOperationException("Creature factory returned no geometry.");
        var size=_size(value);
        if(size<0)throw new InvalidOperationException("Invalid generated geometry size.");
        if(size>_vertexBudget)return value;
        while(_entries.Count>=_capacity||_vertices+size>_vertexBudget)
        {
            var last=_lru.Last!;_vertices-=last.Value.Vertices;
            _entries.Remove(last.Value.Key);_lru.RemoveLast();
        }
        _entries.Add(key,_lru.AddFirst(new Entry(key,value,size)));_vertices+=size;
        return value;
    }

    public void Clear(){_entries.Clear();_lru.Clear();_vertices=0;}
}

/// <summary>Canonical, versioned value key. Sort the legacy torso dictionary,
/// retain ordered noise layers, and sort material regions (order-independent).
/// Do not key solely on the seed or on runtime object hash codes.</summary>
public static class CreatureGenerationKey
{
    private static readonly JsonSerializerOptions Options=new(){IncludeFields=true};

    public static string Humanoid(HumanoidMonsterParameters p,HeadLandmarks landmarks,bool eyes)
        =>JsonSerializer.Serialize(new
        {
            Version=CreatureGenerationIdentity.CurrentVersion,NoiseVersion=Noise.SurfaceNoiseSampler.Version,
            Body=new {Torso=p.Body.Torso.OrderBy(v=>v.Key).ToArray(),p.Body.Neck,p.Body.LeftArm,p.Body.RightArm,
                p.Body.LeftHand,p.Body.RightHand,p.Body.Lower},
            p.Head,p.Shape,p.Anatomy,p.Attachments,p.Identity,landmarks,eyes,
            Surface=CanonicalSurface(p.Surface)
        },Options);

    public static string Arachnid(ArachnidParameters p,CreatureVisualSettings surface)
        =>JsonSerializer.Serialize(new {Version=CreatureGenerationIdentity.CurrentVersion,NoiseVersion=Noise.SurfaceNoiseSampler.Version,Parameters=p,
            Surface=CanonicalSurface(surface)},Options);

    private static object CanonicalSurface(CreatureVisualSettings s)=>new
    {
        s.Noise.Enabled,s.Noise.ProtectJoints,s.Noise.Layers,
        s.Materials.Default,s.Materials.Seed,Regions=s.Materials.Regions.OrderBy(r=>r.Region,StringComparer.Ordinal).ToArray()
    };
}
