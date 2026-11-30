using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Interfaces;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;

public sealed record ProcessingQueueEntry(EntityId ChunkId,MaterialInstance Input);
public sealed record ProcessingBatchResult(IReadOnlyList<Stage1ProcessResult> Results,double EssenceChange);
public sealed record ProcessingSettings(DefinitionId RecipeId,double Setting,double Magic,bool Combine);

/// <summary>Engine-independent workshop commands using the original recipe service.
/// A queue is a reservation against physical inventory IDs, not a second inventory.</summary>
public sealed class ProcessingWorkspace
{
    private readonly Character _character;
    private readonly IDefinitionStore _defs;
    private readonly IStage1ProcessingService _service;
    private readonly List<ProcessingQueueEntry> _queue=new();
    private readonly Func<IReadOnlyList<PlacedObject>> _scrap;
    public ProcessingWorkspace(Character character,IDefinitionStore definitions,IStage1ProcessingService service,
        Func<IReadOnlyList<PlacedObject>>? scrap=null)
    {
        _character=character;_defs=definitions;_service=service;_scrap=scrap??(()=>[]);
        foreach(var chunk in character.ResourceChunks.Values)
            if(!chunk.HasDensityResolver&&_defs.GetAllMaterials().Any(m=>m.Id==chunk.MaterialId))
                chunk.BindDensityResolver(id=>_defs.GetMaterial(id).BaseProps.Density);
    }

    public IReadOnlyList<ProcessingQueueEntry> Queue=>_queue;
    public double Essence=>_character.Essence;
    public IReadOnlyList<ResourceChunkEntity> Stock=>_character.ResourceChunks.Values
        .Where(c=>c.IsActive&&double.IsFinite(c.Mass)&&c.Mass>0&&_defs.GetAllMaterials().Any(m=>m.Id==c.MaterialId))
        .OrderBy(c=>c.MaterialId.Value,StringComparer.Ordinal).ThenBy(c=>c.Id.Value).ToArray();
    public IReadOnlyList<PlacedObject> Scrap=>_scrap().Where(o=>o.IsActive&&o.IsScrap&&float.IsFinite(o.Mass)&&o.Mass>0&&
        _defs.GetAllMaterials().Any(m=>m.Id==o.MaterialId)).ToArray();
    public double Available(EntityId id)=>Math.Max(0,(_character.GetResourceChunk(id)?.Mass??0)-
        _queue.Where(q=>q.ChunkId==id).Sum(q=>q.Input.Quantity));
    public MaterialInstance Describe(ResourceChunkEntity chunk)=>MaterialInstanceAdapter.WorkshopInput(chunk,_defs,chunk.Mass);
    public IReadOnlyList<ProcessingRecipeDef> Recipes(MaterialInstance input)=>_defs.GetRecipesForMaterial(input.MaterialId)
        .Where(r=>r.IsValid&&r.RequiredInputState==input.State&&r.MinProcessedTier<=input.ProcessedTier).ToArray();

    public void Enqueue(EntityId id,double mass)
    {
        if(!double.IsFinite(mass)||mass<=0||mass>Available(id)+1e-8)
            throw new ArgumentException("Invalid or unavailable input mass.");
        var chunk=Stock.FirstOrDefault(c=>c.Id==id)??throw new InvalidOperationException("Resource chunk unavailable.");
        _queue.Add(new(id,MaterialInstanceAdapter.WorkshopInput(chunk,_defs,mass)));
    }
    public void RemoveAt(int index)
    {
        if(index<0||index>=_queue.Count)throw new ArgumentOutOfRangeException(nameof(index));
        _queue.RemoveAt(index);
    }
    public void Clear()=>_queue.Clear();

    public Stage1ProcessRequest BuildRequest(ProcessingQueueEntry entry,ProcessingSettings settings)
    {
        if(!double.IsFinite(settings.Setting)||settings.Setting<0||!double.IsFinite(settings.Magic)||settings.Magic<0)
            throw new ArgumentException("Invalid heat, force or magic setting.");
        var recipe=_defs.GetProcessingRecipe(settings.RecipeId);
        var magic=recipe.ProcessType==ProcessType.Extraction?0:settings.Magic;
        return new Stage1ProcessRequest(_character.Id,new[]{entry.Input},recipe.Id,
            MagicAugmentationAmount:magic,HeatSetting:recipe.ProcessType==ProcessType.Mechanical?null:settings.Setting,
            ForceSetting:recipe.ProcessType==ProcessType.Mechanical?settings.Setting:null);
    }
    public ProcessingMetrics? Predict(ProcessingSettings settings)
    {
        if(_queue.Count==0)return null;
        var request=BuildRequest(_queue[0],settings);
        return _service.ValidateRequest(request,_defs).IsValid?_service.PredictOutcome(request,_defs):null;
    }

    public ProcessingBatchResult Process(ProcessingSettings settings)
    {
        if(_queue.Count==0)throw new InvalidOperationException("Processing queue is empty.");
        var selected=(settings.Combine?_queue.ToArray():new[]{_queue[0]});
        var recipe=_defs.GetProcessingRecipe(settings.RecipeId);
        var requests=selected.Select(e=>BuildRequest(e,settings)).ToArray();
        var magic=requests[0].MagicAugmentationAmount;
        if(!double.IsFinite(_character.Essence)||_character.Essence<magic)
            throw new InvalidOperationException("Not enough essence.");
        ValidateStock(selected);
        foreach(var request in requests)
        {
            var validation=_service.ValidateRequest(request,_defs);
            if(!validation.IsValid)throw new InvalidOperationException(validation.ErrorMessage??"Invalid processing request.");
        }
        // Execute individually to distinguish preserved and consumed inputs even
        // in a mixed-outcome batch. All recipe calculations remain in Stage1.
        var results=requests.Select(r=>_service.Process(r,_defs)).ToArray();
        var consume=selected.Where((_,i)=>!results[i].InputPreserved)
            .GroupBy(e=>e.ChunkId).ToDictionary(g=>g.Key,g=>g.Sum(e=>e.Input.Quantity));
        var outputs=new List<MaterialInstance>();double essence=0;
        foreach(var result in results)
        {
            if(result.InputPreserved)continue;
            foreach(var output in new[]{result.PrimaryOutput,result.WasteOutput,result.ByproductOutput})
            {
                if(output is null)continue;
                if(!double.IsFinite(output.Quantity)||output.Quantity<0)throw new InvalidOperationException("Invalid recipe output quantity.");
                if(output.Quantity==0)continue;
                if(output.State==MaterialState.Energy&&recipe.ProcessType==ProcessType.Extraction)essence+=output.Quantity;
                else outputs.Add(output);
            }
        }
        if(!double.IsFinite(_character.Essence-magic+essence))throw new InvalidOperationException("Invalid essence output.");
        var chunks=(settings.Combine?CombineCompatible(outputs):outputs).Select(o=>MaterialInstanceAdapter.WorkshopOutput(o,_defs)).ToArray();
        Commit(consume,chunks,essence-magic);
        _queue.RemoveRange(0,selected.Length);
        return new(results,essence-magic);
    }

    private void ValidateStock(IReadOnlyList<ProcessingQueueEntry> entries)
    {
        foreach(var group in entries.GroupBy(e=>e.ChunkId))
        {
            var chunk=_character.GetResourceChunk(group.Key);
            if(chunk is null||!chunk.IsActive||!double.IsFinite(chunk.Mass)||chunk.Mass+1e-7<group.Sum(e=>e.Input.Quantity))
                throw new InvalidOperationException("Queued stock is no longer available.");
            foreach(var entry in group)
                if(MaterialInstanceAdapter.WorkshopInput(chunk,_defs,entry.Input.Quantity)!=entry.Input)
                    throw new InvalidOperationException("Queued material properties changed; reselect stock.");
        }
    }

    private static List<MaterialInstance> CombineCompatible(List<MaterialInstance> outputs)
        =>outputs.GroupBy(o=>o with{Quantity=0,Purity=0}).Select(g=>
        {
            var mass=g.Sum(o=>o.Quantity);
            return g.First() with{Quantity=mass,Purity=Math.Round(Math.Clamp(g.Sum(o=>o.Purity*o.Quantity)/mass,0,1),2)};
        }).ToList();

    private void Commit(Dictionary<EntityId,double> consumption,IReadOnlyList<ResourceChunkEntity> outputs,double essence)
    {
        var snapshots=consumption.Keys.Select(id=>_character.GetResourceChunk(id)!)
            .Select(c=>new ChunkSnapshot(c,c.Width,c.Height,c.Depth,c.IsActive)).ToArray();
        var before=_character.Essence;
        try
        {
            foreach(var (id,mass) in consumption)
            {
                var chunk=_character.GetResourceChunk(id)!;
                if(ResourceChunkService.ConsumeMass(chunk,mass)+1e-7<mass)
                    throw new InvalidOperationException("Resource consumption failed.");
                if(!chunk.IsActive)_character.RemoveResourceChunk(id);
            }
            foreach(var chunk in outputs)_character.AddResourceChunk(chunk);
            _character.Essence+=essence;
        }
        catch
        {
            foreach(var chunk in outputs)_character.RemoveResourceChunk(chunk.Id);
            foreach(var s in snapshots)
            {
                s.Chunk.Width=s.Width;s.Chunk.Height=s.Height;s.Chunk.Depth=s.Depth;s.Chunk.IsActive=s.Active;
                _character.AddResourceChunk(s.Chunk);
            }
            _character.Essence=before;
            throw;
        }
    }

    public ResourceChunkEntity ReprocessScrap(Guid id)
    {
        var obj=Scrap.FirstOrDefault(o=>o.ObjectId==id)??throw new InvalidOperationException("Scrap is no longer available.");
        var recipe=ScrapProcessingRecipe.FromScrap(obj.MaterialId,obj.Mass);
        var density=_defs.GetMaterial(obj.MaterialId).BaseProps.Density;
        if(!double.IsFinite(density)||density<=0)throw new InvalidOperationException("Invalid scrap material density.");
        var chunk=ResourceChunkService.CreateFromMass(recipe.MaterialId,recipe.OutputMassKg,density,.85,1);
        _character.AddResourceChunk(chunk);
        obj.IsActive=false;
        return chunk;
    }
    private sealed record ChunkSnapshot(ResourceChunkEntity Chunk,double Width,double Height,double Depth,bool Active);
}
