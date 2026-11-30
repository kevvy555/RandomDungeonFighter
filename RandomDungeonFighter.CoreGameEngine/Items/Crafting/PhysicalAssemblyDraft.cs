using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Items.Crafting;

/// <summary>Assembly workspace over real item parts and the existing fabrication and graph services.
/// Materials are reserved in the draft, then consumed only when the item is accepted.
/// Closing a draft therefore cannot lose or duplicate inventory.</summary>
public sealed class PhysicalAssemblyDraft
{
    private readonly Character _character;
    private readonly IDefinitionStore _defs;
    private readonly IPartFabricationService _fabrication;
    private readonly IItemAssemblyService _assembly;
    private readonly IAssemblyQueryService _queries;
    private readonly IValidationService _validation;
    private readonly PhysicalAssemblySnap _snap;
    private readonly ValidationContext _context;
    private readonly Dictionary<EntityId,(DefinitionId Material,double Mass)> _reservations=new();
    private readonly List<string> _events=new();
    public ItemInstance Item {get;private set;}
    public IReadOnlyList<string> Events=>_events;
    public bool Completed {get;private set;}

    public PhysicalAssemblyDraft(Character character,IDefinitionStore defs,IPartFabricationService fabrication,
        IItemAssemblyService assembly,IAssemblyQueryService queries,IValidationService validation)
    {
        _character=character;_defs=defs;_fabrication=fabrication;_assembly=assembly;_queries=queries;_validation=validation;
        _snap=new(queries);_context=new(GameMode.PvE,defs.DefinitionVersion,defs.Limits,ValidationScope.Assembly);
        Item=new(new SchemaVersion(1),defs.DefinitionVersion,EntityId.New(),new EntityId(Guid.Empty));
    }

    // Retain legacy AssemblyCanvasScene's approved material-cost rule. Do not
    // reinterpret the legacy authored dimensions as metres or rebalance crafting.
    public static double MaterialCost(PartDef part)=>Math.Max(1,part.DefaultWidth*part.DefaultHeight/100);
    public double Reserved(DefinitionId material)=>_reservations.Values.Where(r=>r.Material==material).Sum(r=>r.Mass);
    public double Available(DefinitionId material)=>Math.Max(0,_character.GetChunksByMaterial(material).Sum(c=>c.Mass)-Reserved(material));

    public EntityId Add(DefinitionId definition,DefinitionId material,Transform3D transform)
    {
        EnsureOpen();CheckTransform(transform);
        if(!_defs.TryGetPart(definition,out var part))throw new InvalidOperationException("Missing part definition.");
        if(!_defs.GetAllMaterials().Any(m=>m.Id==material))throw new InvalidOperationException("Select a real material.");
        var summary=_character.GetMaterialSummaries().FirstOrDefault(m=>m.MaterialId==material);
        var cost=MaterialCost(part);
        if(!double.IsFinite(cost)||summary is null||Available(material)+.000001<cost)
            throw new InvalidOperationException($"Insufficient material: need {cost:F3} kg.");
        if(Item.Parts.Count>=_defs.Limits.MaxTotalParts)throw new InvalidOperationException("Part limit reached.");
        var result=_fabrication.Craft(new CraftPartRequest(_character.Id,definition,material,summary.MQ,
            [],null,0,new PartBuildParameters(transform.To2D(),[])),_defs);
        var instance=result.Part;
        instance.Transform=transform;instance.AQ=(int)Math.Clamp(_character.CraftingSkill,0,100);
        if(Item.Parts.Count==0)
            Item=_assembly.CreateEmptyItem(instance,new SchemaVersion(1),_defs.DefinitionVersion).Item;
        else Item.Parts.Add(instance.PartId,instance);
        _reservations.Add(instance.PartId,(material,cost));
        _events.Add($"Added {part.DisplayName}; reserved {cost:F3} kg.");
        return instance.PartId;
    }

    public void Move(EntityId id,Transform3D target)
    {
        EnsureOpen();CheckTransform(target);
        if(!Item.Parts.TryGetValue(id,out var part))throw new InvalidOperationException("Select a part.");
        var connected=_queries.GetConnectedParts(Item,id);
        var old=part.Transform;
        // Translate connected groups together. Orientation edits on a connected
        // group must first detach, so established anchors cannot silently separate.
        if(connected.Count>1&&(target.RotationDeg!=old.RotationDeg||target.RotationXDeg!=old.RotationXDeg||
            target.RotationYDeg!=old.RotationYDeg||target.ScaleX!=old.ScaleX||target.ScaleY!=old.ScaleY||target.ScaleZ!=old.ScaleZ))
            throw new InvalidOperationException("Detach the part before changing its orientation or scale.");
        var changes=connected.Select(key=>(Id:key,Transform:key==id?target:Item.Parts[key].Transform with
        {
            X=Item.Parts[key].Transform.X+target.X-old.X,
            Y=Item.Parts[key].Transform.Y+target.Y-old.Y,
            Z=Item.Parts[key].Transform.Z+target.Z-old.Z
        })).ToArray();
        foreach(var change in changes)CheckTransform(change.Transform);
        foreach(var change in changes)Item.Parts[change.Id].Transform=change.Transform;
    }

    public IReadOnlyList<PhysicalSnapCandidate> Candidates(EntityId id,double distance)
    {
        if(!Item.Parts.TryGetValue(id,out var child)||id==Item.RootPartId||
            Item.Connections.Any(c=>c.ChildPartId==id||c.ParentPartId==id)||
            !_defs.TryGetPart(child.DefinitionId,out var part))return [];
        var kind=part.Category==PartCategory.Augment?AnchorKind.Augment:AnchorKind.Major;
        return _snap.Find(Item,id,kind,distance,_defs,_context)
            .Where(c=>Reachable().Contains(c.Slot.PartId)).ToArray();
    }

    public void Attach(EntityId id,PhysicalSnapCandidate selected,double distance)
    {
        EnsureOpen();
        var candidate=Candidates(id,distance).FirstOrDefault(c=>c.Slot==selected.Slot&&c.ChildAnchorSlotId==selected.ChildAnchorSlotId)
            ??throw new InvalidOperationException("Anchor is no longer available.");
        var part=Item.Parts[id];var previous=part.Transform;
        part.Transform=candidate.SnappedTransform;
        try
        {
            var result=_assembly.Attach(Item,new(Item.ItemId,candidate.Slot.PartId,id,candidate.Slot.AnchorKind,
                candidate.Slot.AnchorSlotId),_defs,_validation,_context);
            if(!result.Validation.IsValid)throw new InvalidOperationException(Message(result.Validation));
        }
        catch{part.Transform=previous;throw;}
        _events.Add($"Attached to {candidate.Slot.AnchorSlotId}.");
    }

    public void Detach(EntityId id)
    {
        EnsureOpen();if(id==Item.RootPartId)throw new InvalidOperationException("Cannot detach root.");
        if(!Item.Parts.ContainsKey(id))throw new InvalidOperationException("Missing part.");
        // The runtime detach service deletes disconnected parts. In a workspace
        // retain the actual loose parts and their reservations for reattachment.
        Item.Connections.RemoveAll(c=>c.ChildPartId==id||c.ParentPartId==id);
        _events.Add("Detached part; material remains reserved.");
    }

    public void Remove(EntityId id)
    {
        EnsureOpen();
        if(id==Item.RootPartId&&Item.Parts.Count>1)throw new InvalidOperationException("Remove other parts before root.");
        if(!Item.Parts.ContainsKey(id))throw new InvalidOperationException("Missing part.");
        Item.Connections.RemoveAll(c=>c.ChildPartId==id||c.ParentPartId==id);
        Item.Parts.Remove(id);_reservations.Remove(id);
        if(id==Item.RootPartId)Item.RootPartId=new(Guid.Empty);
        _events.Add("Removed part; reservation released.");
    }

    public void ValidateReady(string name)
    {
        EnsureOpen();
        if(string.IsNullOrWhiteSpace(name))throw new InvalidOperationException("Name is required.");
        if(Item.Parts.Count==0||Reachable().Count!=Item.Parts.Count)
            throw new InvalidOperationException("All parts must be connected to the root.");
        foreach(var p in Item.Parts.Values)
        {
            if(!_defs.TryGetPart(p.DefinitionId,out var def)||!_reservations.TryGetValue(p.PartId,out var reservation)||
               reservation.Material!=p.MaterialId||Math.Abs(reservation.Mass-MaterialCost(def))>.000001)
                throw new InvalidOperationException("A part definition or material changed; rebuild that part.");
            CheckTransform(p.Transform);
        }
        foreach(var r in _reservations.Values.GroupBy(r=>r.Material))
            if(_character.GetChunksByMaterial(r.Key).Sum(c=>c.Mass)+.000001<r.Sum(x=>x.Mass))
                throw new InvalidOperationException("Reserved material is no longer available.");
        var validation=_validation.ValidateItemGraph(Item,_context);
        if(!validation.IsValid)throw new InvalidOperationException(Message(validation));
    }

    public void Finalize(string name,Func<ItemInstance,bool> store)
    {
        ArgumentNullException.ThrowIfNull(store);
        ValidateReady(name);
        var requirements=_reservations.Values.GroupBy(r=>r.Material).ToDictionary(g=>g.Key,g=>g.Sum(x=>x.Mass));
        var snapshots=requirements.Keys.SelectMany(m=>_character.GetChunksByMaterial(m))
            .Select(c=>new ChunkSnapshot(c,c.Width,c.Height,c.Depth,c.IsActive)).ToArray();
        var previousName=Item.Name;var previousState=Item.LifecycleState;
        try
        {
            var result=_assembly.Finalize(Item,_defs,_validation,_context);
            if(!result.Validation.IsValid)throw new InvalidOperationException(Message(result.Validation));
            Item.Name=name.Trim();
            foreach(var (material,mass) in requirements)
                if(_character.DeductChunkMass(material,mass)+.000001<mass)
                    throw new InvalidOperationException("Material consumption failed.");
            if(!store(Item))throw new InvalidOperationException("No inventory space for the finished item.");
            Completed=true;_events.Add("Finalized item.");
        }
        catch
        {
            foreach(var snapshot in snapshots)
            {
                var c=snapshot.Chunk;c.Width=snapshot.Width;c.Height=snapshot.Height;c.Depth=snapshot.Depth;
                c.IsActive=snapshot.Active;_character.AddResourceChunk(c);
            }
            Item.Name=previousName;Item.LifecycleState=previousState;
            throw;
        }
    }

    private HashSet<EntityId> Reachable()
    {
        var seen=new HashSet<EntityId>();
        if(!Item.Parts.ContainsKey(Item.RootPartId))return seen;
        var pending=new Queue<EntityId>();pending.Enqueue(Item.RootPartId);
        while(pending.TryDequeue(out var id))
            if(seen.Add(id))foreach(var edge in Item.Connections.Where(e=>e.ParentPartId==id))
                if(Item.Parts.ContainsKey(edge.ChildPartId))pending.Enqueue(edge.ChildPartId);
        return seen;
    }
    private void CheckTransform(Transform3D t)
    {
        if(new[]{t.X,t.Y,t.Z,t.RotationDeg,t.RotationXDeg,t.RotationYDeg,t.ScaleX,t.ScaleY,t.ScaleZ}.Any(v=>!double.IsFinite(v))||
            new[]{t.ScaleX,t.ScaleY,t.ScaleZ}.Any(s=>s<=0||s>_defs.Limits.MaxPartScaleMultiplier))
            throw new ArgumentException("Invalid part transform.");
    }
    private void EnsureOpen(){if(Completed)throw new InvalidOperationException("Item already finalized.");}
    private static string Message(ValidationResult result)=>string.Join("; ",result.Violations.Select(v=>v.Message));
    private sealed record ChunkSnapshot(ResourceChunkEntity Chunk,double Width,double Height,double Depth,bool Active);
}
