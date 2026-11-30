using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Processing.Services;

public sealed class ProcessingWorkspaceTest
{
    private string _dir=null!;
    private Character _character=null!;
    private GameDefinitionStore _defs=null!;
    private ProcessingWorkspace _work=null!;
    private List<PlacedObject> _scrap=null!;
    private static DefinitionId Id(string id)=>new(id);
    [SetUp]
    public void SetUp()
    {
        _dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        var library=new StubPartDefinitionService(new PartLibraryStorage(Path.Combine(_dir,"parts.json")),true);
        var doc=new GameDefinitionsDocument();
        doc.Recipes.AddRange(new[]{ExampleProcessingRecipes.CrushIronOre,ExampleProcessingRecipes.SmeltIronOrePowder,
            ExampleProcessingRecipes.CastIronIngot,ExampleProcessingRecipes.PurifyIronIngot,
            ExampleProcessingRecipes.StabilizeDragonbone,ExampleProcessingRecipes.ExtractCrystalEssence});
        foreach(var id in new[]{"mat_iron_ore","mat_iron_ore_powder","mat_molten_iron","mat_slag","mat_iron_ingot",
            "mat_refined_iron_ingot","mat_iron_impurities","mat_dragonbone","mat_dragonbone_stabilized",
            "mat_crystal","mat_crystal_drained","mat_essence_energy"})
            doc.Materials.Add(new MaterialDef(Id(id),id,new MaterialProps(1000,1,1,1,1,1,50,10)));
        _defs=new(doc,library);_character=new Character{Id=EntityId.New(),Name="Test",Essence=20};_scrap=[];
        _work=new(_character,_defs,new Stage1ProcessingService(),()=>_scrap);
    }
    [TearDown] public void TearDown()=>Directory.Delete(_dir,true);
    private ResourceChunkEntity Chunk(string material,double mass,double purity=.8,double yield=.6)
    {
        var chunk=ResourceChunkService.CreateFromMass(Id(material),mass,1000,purity,yield);
        _character.AddResourceChunk(chunk);return chunk;
    }
    private double Mass(string material)=>_character.GetChunksByMaterial(Id(material)).Sum(c=>c.Mass);
    private ProcessingBatchResult Run(ProcessingRecipeDef recipe,double setting=0,bool combine=false,double magic=0)
        =>_work.Process(new(recipe.Id,setting,magic,combine));
    private void All(ResourceChunkEntity chunk)=>_work.Enqueue(chunk.Id,_work.Available(chunk.Id));

    [Test]
    public void QueueIsReservationAndCancelDoesNotChangeInventory()
    {
        var c=Chunk("mat_iron_ore",10);var before=c.Mass;
        _work.Enqueue(c.Id,3);_work.Enqueue(c.Id,2);
        Assert.That(_work.Available(c.Id),Is.EqualTo(before-5));
        Assert.Throws<ArgumentException>(()=>_work.Enqueue(c.Id,before));
        _work.RemoveAt(1);_work.Clear();
        Assert.That(_character.GetResourceChunk(c.Id),Is.SameAs(c));
        Assert.That(c.Mass,Is.EqualTo(before));Assert.That(_work.Queue,Is.Empty);
    }

    [Test]
    public void CrushSmeltCastAndPurifyRetainStateAndConservePhysicalMass()
    {
        var c=Chunk("mat_iron_ore",10);var original=c.Mass;
        All(c);Run(ExampleProcessingRecipes.CrushIronOre,100);
        var powder=_character.GetChunksByMaterial(Id("mat_iron_ore_powder")).Single();
        Assert.That(powder.ProcessingState!.State,Is.EqualTo(MaterialState.Granular));
        Assert.That(powder.ProcessingState.ProcessedTier,Is.EqualTo(1));
        All(powder);Run(ExampleProcessingRecipes.SmeltIronOrePowder,800);
        var molten=_character.GetChunksByMaterial(Id("mat_molten_iron")).Single();
        Assert.That(molten.Mass,Is.EqualTo(original*.6).Within(.0001));
        Assert.That(Mass("mat_slag"),Is.EqualTo(original*.4).Within(.0001));
        Assert.That(molten.ProcessingState!.State,Is.EqualTo(MaterialState.Liquid));
        All(molten);Run(ExampleProcessingRecipes.CastIronIngot,400);
        var ingot=_character.GetChunksByMaterial(Id("mat_iron_ingot")).Single();
        Assert.That(ingot.ProcessingState!.ProcessedTier,Is.EqualTo(3));
        All(ingot);Run(ExampleProcessingRecipes.PurifyIronIngot,900);
        Assert.That(_character.GetChunksByMaterial(Id("mat_refined_iron_ingot")).Single().ProcessingState!.ProcessedTier,Is.EqualTo(4));
        Assert.That(_character.ResourceChunks.Values.Sum(x=>x.Mass),Is.EqualTo(original).Within(.001));
    }

    [Test]
    public void FailedForcePreservesOriginalChunkAndPartialSuccessLeavesUnrelatedStock()
    {
        var c=Chunk("mat_iron_ore",10);var unrelated=Chunk("mat_crystal",2);
        var before=c.Mass;_work.Enqueue(c.Id,2);
        var failure=Run(ExampleProcessingRecipes.CrushIronOre,10);
        Assert.That(failure.Results.Single().InputPreserved,Is.True);
        Assert.That(c.Mass,Is.EqualTo(before));Assert.That(_work.Queue,Is.Empty);
        _work.Enqueue(c.Id,2);Run(ExampleProcessingRecipes.CrushIronOre,100);
        Assert.That(c.Mass,Is.EqualTo(before-2).Within(.0001));
        Assert.That(Mass("mat_iron_ore_powder"),Is.EqualTo(2).Within(.0001));
        Assert.That(_character.GetResourceChunk(unrelated.Id),Is.SameAs(unrelated));
    }

    [Test]
    public void InvalidMixedBatchAndInsufficientEssenceLeaveQueueAndStockIntact()
    {
        var a=Chunk("mat_iron_ore",4);var b=Chunk("mat_crystal",3);
        All(a);All(b);var before=a.Mass+b.Mass;
        Assert.Throws<InvalidOperationException>(()=>Run(ExampleProcessingRecipes.CrushIronOre,100,true));
        Assert.That(_work.Queue.Count,Is.EqualTo(2));
        _work.RemoveAt(1);
        Assert.Throws<InvalidOperationException>(()=>Run(ExampleProcessingRecipes.CrushIronOre,100,false,21));
        Assert.That(_work.Queue.Count,Is.EqualTo(1));Assert.That(a.Mass+b.Mass,Is.EqualTo(before));
        Assert.That(_character.Essence,Is.EqualTo(20));
    }

    [Test]
    public void CombineCompatibleOutputsAndSingleModeConsumesOnlyFirst()
    {
        var a=Chunk("mat_iron_ore",4);var b=Chunk("mat_iron_ore",6);
        All(a);All(b);Run(ExampleProcessingRecipes.CrushIronOre,100);
        Assert.That(_work.Queue.Count,Is.EqualTo(1));Assert.That(_character.GetResourceChunk(b.Id),Is.SameAs(b));
        var c=Chunk("mat_iron_ore",2);All(c);Run(ExampleProcessingRecipes.CrushIronOre,100,true);
        Assert.That(_work.Queue,Is.Empty);
        Assert.That(_character.GetChunksByMaterial(Id("mat_iron_ore_powder")).Count(),Is.EqualTo(2));
        Assert.That(Mass("mat_iron_ore_powder"),Is.EqualTo(12).Within(.001));
    }

    [Test]
    public void ExtractionCreditsEssenceAndRetainsDrainedByproduct()
    {
        var c=Chunk("mat_crystal",2);var before=c.Mass;All(c);
        var r=Run(ExampleProcessingRecipes.ExtractCrystalEssence,0,false,100);
        Assert.That(r.EssenceChange,Is.EqualTo(before*8).Within(.0001));
        Assert.That(_character.Essence,Is.EqualTo(20+before*8).Within(.0001));
        Assert.That(Mass("mat_crystal_drained"),Is.EqualTo(before).Within(.0001));
        Assert.That(Mass("mat_essence_energy"),Is.Zero);
        Assert.That(_character.GetChunksByMaterial(Id("mat_crystal_drained")).Single().ProcessingState!.EffectiveProps.InherentEssence,
            Is.EqualTo(2).Within(.0001));
    }

    [Test]
    public void StabilisationAndProcessedStateSurviveCharacterMapping()
    {
        var c=Chunk("mat_dragonbone",2);All(c);Run(ExampleProcessingRecipes.StabilizeDragonbone);
        var output=_character.GetChunksByMaterial(Id("mat_dragonbone_stabilized")).Single();
        Assert.That(output.ProcessingState!.EffectiveProps.Stability,Is.EqualTo(75));
        var restored=_character.ToDto().ToDomain();
        var same=restored.GetResourceChunk(output.Id)!;
        Assert.That(same.ProcessingState,Is.EqualTo(output.ProcessingState));
        Assert.That(same.Purity,Is.EqualTo(output.Purity));
        same.BindDensityResolver(_=>1000);
        Assert.That(same.Mass,Is.EqualTo(output.Mass).Within(.0001));
        Assert.That(ResourceChunkService.CanMerge(same,Chunk("mat_dragonbone_stabilized",1)),Is.False);
    }

    [Test]
    public void ScrapRecoveryUsesExistingYieldAndCannotBeRepeated()
    {
        var scrap=new PlacedObject{ObjectId=Guid.NewGuid(),MaterialId=Id("mat_iron_ingot"),Mass=10,IsScrap=true};
        _scrap.Add(scrap);var recovered=_work.ReprocessScrap(scrap.ObjectId);
        Assert.That(recovered.Mass,Is.EqualTo(9).Within(.0001));
        Assert.That(scrap.IsActive,Is.False);
        Assert.Throws<InvalidOperationException>(()=>_work.ReprocessScrap(scrap.ObjectId));
    }

    [Test]
    public void SubGramProcessingDoesNotRoundUpOrDiscardPositiveRemainder()
    {
        var chunk=Chunk("mat_iron_ore",.0008);
        var original=chunk.Mass;
        _work.Enqueue(chunk.Id,.0003);Run(ExampleProcessingRecipes.CrushIronOre,100);
        Assert.That(chunk.IsActive,Is.True);
        Assert.That(chunk.Mass,Is.EqualTo(original-.0003).Within(1e-10));
        Assert.That(Mass("mat_iron_ore_powder"),Is.EqualTo(.0003).Within(1e-10));
    }

    [Test]
    public void ConsumedScrapStateSurvivesWorldObjectMapping()
    {
        var scrap=new PlacedObject{ObjectId=Guid.NewGuid(),MaterialId=Id("mat_iron_ingot"),Mass=10,IsScrap=true};
        _scrap.Add(scrap);
        _work.ReprocessScrap(scrap.ObjectId);
        var restored=RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers.PlacedObjectMapper.Deserialize(
            RandomDungeonFighter.CoreGameEngine.Gameplay.Mappers.PlacedObjectMapper.Serialize(scrap));
        Assert.That(restored.IsActive,Is.False);
        Assert.That(restored.IsScrap,Is.True);
        _scrap.Clear();_scrap.Add(restored);
        Assert.Throws<InvalidOperationException>(()=>_work.ReprocessScrap(restored.ObjectId));
    }
}
