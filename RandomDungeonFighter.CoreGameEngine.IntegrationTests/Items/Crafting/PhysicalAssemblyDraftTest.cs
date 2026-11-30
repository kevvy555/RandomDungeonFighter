using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Crafting;

public sealed class PhysicalAssemblyDraftTest
{
    private string _directory=null!;
    private Character _character=null!;
    private GameDefinitionStore _definitions=null!;
    private DefinitionId _partId,_materialId;
    private ResourceChunkEntity _chunk=null!;
    [SetUp]
    public void SetUp()
    {
        _directory=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        var library=new StubPartDefinitionService(new PartLibraryStorage(Path.Combine(_directory,"parts.json")),true);
        var editor=new PartAuthoringEditor(library);
        var part=editor.NewPart() with{DefaultWidth=10,DefaultHeight=10,DefaultDepth=10};
        part=part with{Anchors=new[]
        {
            new AnchorAuthoringDef("major_0",AnchorKind.Major,.5,.5, false,1,NormalizedZ:1),
            new AnchorAuthoringDef("major_1",AnchorKind.Major,.5,.5, false,1,NormalizedZ:0)
        }};
        editor.Save(part,true);_partId=part.Id;
        _materialId=new("test_iron");
        var doc=new GameDefinitionsDocument();
        doc.Materials.Add(new MaterialDef(_materialId,"Iron",new MaterialProps(1000,50,50,50,0,0,50,0),MaterialCategory.RefinedMetal));
        _definitions=new(doc,library);
        _character=new Character{CraftingSkill=50};
        _chunk=ResourceChunkService.CreateFromMass(_materialId,20,1000,.8);
        _chunk.IsActive=true;_character.AddResourceChunk(_chunk);
    }
    [TearDown] public void TearDown()=>Directory.Delete(_directory,true);
    private PhysicalAssemblyDraft Draft()
    {
        var validation=new ValidationService();
        return new(_character,_definitions,new PartFabricationService(validation),new ItemAssemblyService(),new AssemblyQueryService(),validation);
    }
    private double Mass()=>_character.GetChunksByMaterial(_materialId).Sum(c=>c.Mass);
    private EntityId Add(PhysicalAssemblyDraft draft,double z=0)=>draft.Add(_partId,_materialId,Transform3D.Identity with{Z=z});

    [Test]
    public void DraftReservesWithoutConsumingAndRemovalReleasesReservation()
    {
        var before=Mass();var draft=Draft();var root=Add(draft);var child=Add(draft,10);
        Assert.That(Mass(),Is.EqualTo(before));
        Assert.That(draft.Reserved(_materialId),Is.EqualTo(2));
        draft.Remove(child);
        Assert.That(draft.Reserved(_materialId),Is.EqualTo(1));
        Assert.That(draft.Item.RootPartId,Is.EqualTo(root));
        Assert.That(Mass(),Is.EqualTo(before));
    }
    [Test]
    public void UnconnectedDraftCannotFinalizeAndFailedStoreRestoresOriginalChunk()
    {
        var before=Mass();var draft=Draft();Add(draft);var child=Add(draft,10);
        Assert.Throws<InvalidOperationException>(()=>draft.Finalize("test",_=>true));
        draft.Remove(child);
        Assert.Throws<InvalidOperationException>(()=>draft.Finalize("test",_=>false));
        Assert.That(_character.GetResourceChunk(_chunk.Id),Is.SameAs(_chunk));
        Assert.That(Mass(),Is.EqualTo(before).Within(.0001));
        Assert.That(draft.Completed,Is.False);
    }
    [Test]
    public void FinalizeConsumesExactlyOnceAndReturnsActualNamedItem()
    {
        var before=Mass();var draft=Draft();Add(draft);
        RandomDungeonFighter.CoreGameEngine.Items.Instances.ItemInstance? stored=null;
        draft.Finalize("Hammer",item=>{stored=item;return true;});
        Assert.That(Mass(),Is.EqualTo(before-1).Within(.001));
        Assert.That(stored,Is.SameAs(draft.Item));
        Assert.That(stored!.Name,Is.EqualTo("Hammer"));
        Assert.That(draft.Completed,Is.True);
        Assert.Throws<InvalidOperationException>(()=>draft.Finalize("Hammer",_=>true));
        Assert.That(Mass(),Is.EqualTo(before-1).Within(.001));
    }
    [Test]
    public void SnapAttachGroupRotateAndDetachPreserveRealPartIdentities()
    {
        var draft=Draft();var root=Add(draft);var child=Add(draft,10.2);
        var candidate=draft.Candidates(child,1).First();
        draft.Attach(child,candidate,1);
        Assert.That(draft.Item.Parts[child].Transform.Z,Is.EqualTo(10).Within(.001));
        Assert.That(draft.Item.Connections.Count,Is.EqualTo(1));
        draft.Move(root,Transform3D.Identity with{RotationXDeg=90});
        Assert.That(draft.Item.Parts[child].Transform.Y,Is.EqualTo(-10).Within(.001));
        Assert.That(draft.Item.Parts[child].Transform.Z,Is.EqualTo(0).Within(.001));
        draft.Detach(child);
        Assert.That(draft.Item.Connections,Is.Empty);
        Assert.That(draft.Item.Parts.ContainsKey(child),Is.True);
        Assert.That(draft.Reserved(_materialId),Is.EqualTo(2));
    }
    [Test]
    public void TemplateRebuildUsesFreshIdsAndCurrentStock()
    {
        var draft=Draft();var root=Add(draft);var child=Add(draft,10);
        draft.Attach(child,draft.Candidates(child,1).First(),1);
        draft.Item.Name="Design";
        var before=Mass();var reopened=Draft();reopened.LoadTemplate(draft.Item);
        Assert.That(reopened.Item.ItemId,Is.Not.EqualTo(draft.Item.ItemId));
        Assert.That(reopened.Item.Parts.Keys.Intersect(draft.Item.Parts.Keys),Is.Empty);
        Assert.That(reopened.Item.Connections.Count,Is.EqualTo(1));
        Assert.That(reopened.Reserved(_materialId),Is.EqualTo(2));
        Assert.That(Mass(),Is.EqualTo(before));
    }
    [Test]
    public void MissingMaterialAndInvalidTransformDoNotCreateParts()
    {
        var draft=Draft();
        Assert.Throws<InvalidOperationException>(()=>draft.Add(_partId,new DefinitionId("missing"),Transform3D.Identity));
        Assert.Throws<ArgumentException>(()=>draft.Add(_partId,_materialId,Transform3D.Identity with{Z=double.NaN}));
        Assert.That(draft.Item.Parts,Is.Empty);
        Assert.That(draft.Reserved(_materialId),Is.Zero);
    }

    [Test]
    public void MisalignedTemplateIsRejectedAndLeavesEmptyDraft()
    {
        var draft=Draft();Add(draft);var child=Add(draft,10);
        draft.Attach(child,draft.Candidates(child,1).First(),1);
        draft.Item.Name="Design";
        draft.Item.Parts[child].Transform=draft.Item.Parts[child].Transform with{Z=30};
        var before=Mass();var reopened=Draft();
        Assert.Throws<InvalidOperationException>(()=>reopened.LoadTemplate(draft.Item));
        Assert.That(reopened.Item.Parts,Is.Empty);
        Assert.That(reopened.Reserved(_materialId),Is.Zero);
        Assert.That(Mass(),Is.EqualTo(before));
    }
}
