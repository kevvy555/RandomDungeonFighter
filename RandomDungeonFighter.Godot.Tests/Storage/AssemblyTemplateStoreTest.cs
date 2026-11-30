using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.DAL.Storage;

namespace RandomDungeonFighter.Godot.Tests.Storage;

public sealed class AssemblyTemplateStoreTest
{
    private string _dir=null!;
    private string FileName=>Path.Combine(_dir,"templates.json");
    [SetUp] public void SetUp(){_dir=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));Directory.CreateDirectory(_dir);}
    [TearDown] public void TearDown()=>Directory.Delete(_dir,true);

    [Test]
    public void TemplateRoundTripPreservesPartIdsConnectionAndAllThreeRotations()
    {
        var design=Design();new AssemblyTemplateStore(FileName).Save("Sword",design);
        var entry=new AssemblyTemplateStore(FileName).Read().Single();
        var preview=entry.CreatePreview();
        Assert.That(preview.Name,Is.EqualTo("Sword"));
        Assert.That(preview.OwnerCharacterId,Is.Null);
        Assert.That(preview.RootPartId,Is.EqualTo(design.RootPartId));
        Assert.That(preview.Parts.Keys,Is.EquivalentTo(design.Parts.Keys));
        Assert.That(preview.Connections,Is.EqualTo(design.Connections));
        foreach(var (id,part) in preview.Parts)
            Assert.That(part.Transform,Is.EqualTo(design.Parts[id].Transform));
    }

    [Test]
    public void DuplicateRequiresExplicitReplaceAndDeletionSurvivesReload()
    {
        var store=new AssemblyTemplateStore(FileName);store.Save("Sword",Design());
        Assert.Throws<InvalidOperationException>(()=>store.Save("sword",Design()));
        var replacement=Design();store.Save("sword",replacement,replace:true);
        Assert.That(store.Read().Single().CreatePreview().RootPartId,Is.EqualTo(replacement.RootPartId));
        store.Delete("SWORD");
        Assert.That(new AssemblyTemplateStore(FileName).Read(),Is.Empty);
    }

    [Test]
    public void FailedWriteLeavesExistingTemplateUnchanged()
    {
        var store=new AssemblyTemplateStore(FileName);var original=Design();store.Save("Sword",original);
        Directory.CreateDirectory(FileName+".tmp");
        Assert.That(()=>store.Save("Sword",Design(),replace:true),Throws.Exception);
        Assert.That(store.Read().Single().CreatePreview().RootPartId,Is.EqualTo(original.RootPartId));
    }

    private static ItemInstance Design()
    {
        var root=EntityId.New();var child=EntityId.New();
        var item=new ItemInstance(new SchemaVersion(1),new DefinitionVersion("v1.0"),EntityId.New(),root)
        {OwnerCharacterId=EntityId.New()};
        item.Parts.Add(root,Part(root,Transform3D.Identity));
        item.Parts.Add(child,Part(child,new Transform3D(1,2,3,45,1,1,1,20,30)));
        item.Connections.Add(new ConnectionInstance(root,child,AnchorKind.Major,"major_0"));
        return item;
    }

    private static ItemPartComponent Part(EntityId id,Transform3D t)
        =>new(id,new DefinitionId("part"),new DefinitionId("iron"),50,50,t,new DurabilityState(1),new InstabilityState(0),1,2,3);
}
