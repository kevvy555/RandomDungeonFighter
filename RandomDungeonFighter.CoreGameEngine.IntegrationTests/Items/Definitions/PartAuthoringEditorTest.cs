using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Definitions;

public sealed class PartAuthoringEditorTest
{
    private string _directory=null!;
    private string PathName=>Path.Combine(_directory,"parts.json");
    [SetUp] public void SetUp(){_directory=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));Directory.CreateDirectory(_directory);}
    [TearDown] public void TearDown(){Directory.Delete(_directory,true);}
    private StubPartDefinitionService Open()=>new(new PartLibraryStorage(PathName),preserveAuthoredLibrary:true);

    [Test]
    public void NewDefinitionRoundTripsAllThreeDimensionsAnchorDepthAndArmourThickness()
    {
        var editor=new PartAuthoringEditor(Open());
        var draft=editor.NewPart() with{DisplayName="Armour",DefaultWidth=10,DefaultHeight=20,DefaultDepth=8,Thickness=.3};
        var anchor=PartAuthoringEditor.NewAnchor(draft,AnchorKind.Major,.2,.7,.75) with{ChildLocalSnapZ=1.25};
        draft=draft with{Anchors=new[]{anchor}};
        editor.Save(draft,true);
        var saved=Open().GetPartById(draft.Id.Value)!;
        Assert.That(saved.DefaultDepth,Is.EqualTo(8));
        Assert.That(saved.Thickness,Is.EqualTo(.3));
        Assert.That(saved.Anchors.Single(),Is.EqualTo(anchor));
        Assert.That(saved.ToPartDef().Anchors.Single().Visual!.LocalZ,Is.EqualTo(2));
        Assert.That(saved.ToPartDef().Anchors.Single().Visual!.ChildLocalSnapZ,Is.EqualTo(1.25));
    }

    [Test]
    public void OldDefinitionWithoutZUsesOriginalCentrePlane()
    {
        File.WriteAllText(PathName,"""
        {"Parts":[{"Id":"old","DisplayName":"Old","Category":"Structural","DefaultWidth":10,"DefaultHeight":20,
        "Anchors":[{"AnchorSlotId":"major_0","Kind":"Major","NormalizedX":0.25,"NormalizedY":0.75,
        "MaxChildren":1,"SnapRadiusLocal":20}]}]}
        """);
        var saved=Open().GetPartById("old")!;
        Assert.That(saved.Anchors.Single().NormalizedZ,Is.EqualTo(.5));
        Assert.That(saved.ToPartDef().Anchors.Single().Visual!.LocalZ,Is.Zero);
        Assert.That(saved.ToPartDef().Anchors.Single().Visual!.LocalX,Is.EqualTo(-2.5));
        Assert.That(saved.ToPartDef().Anchors.Single().Visual!.LocalY,Is.EqualTo(5));
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(double.NaN)]
    public void InvalidDimensionsAreRejectedWithoutChangingLibrary(double depth)
    {
        var library=Open();var editor=new PartAuthoringEditor(library);
        var draft=editor.NewPart() with{DefaultDepth=depth};
        var count=library.GetAllParts().Count;
        Assert.Throws<ArgumentException>(()=>editor.Save(draft,true));
        Assert.That(library.GetAllParts().Count,Is.EqualTo(count));
    }

    [Test]
    public void DuplicateIdsSlotsAndOutOfRangeAnchorDepthAreRejected()
    {
        var library=Open();var editor=new PartAuthoringEditor(library);var draft=editor.NewPart();
        editor.Save(draft,true);
        Assert.Throws<InvalidOperationException>(()=>editor.Save(draft,true));
        var anchor=PartAuthoringEditor.NewAnchor(draft,AnchorKind.Major);
        Assert.Throws<ArgumentException>(()=>editor.Save(draft with{Anchors=new[]{anchor,anchor}},false));
        Assert.Throws<ArgumentException>(()=>editor.Save(draft with{Anchors=new[]{anchor with{NormalizedZ=1.01}}},false));
        Assert.That(library.GetPartById(draft.Id.Value)!.Anchors,Is.Empty);
    }

    [Test]
    public void RemovedAnchorDoesNotRenumberSurvivingSlots()
    {
        var draft=new PartAuthoringEditor(Open()).NewPart();
        var existing=PartAuthoringEditor.NewAnchor(draft,AnchorKind.Major) with{AnchorSlotId="major_2"};
        draft=draft with{Anchors=new[]{existing}};
        var added=PartAuthoringEditor.NewAnchor(draft,AnchorKind.Major);
        Assert.That(added.AnchorSlotId,Is.Not.EqualTo(existing.AnchorSlotId));
        Assert.That(draft.Anchors.Single().AnchorSlotId,Is.EqualTo("major_2"));
    }

    [Test]
    public void DeletingAllDefinitionsDoesNotReseedOnReload()
    {
        var library=Open();var editor=new PartAuthoringEditor(library);
        foreach(var id in library.GetAllParts().Select(p=>p.Id).ToArray())editor.Delete(id);
        Assert.That(Open().GetAllParts(),Is.Empty);
    }

    [Test]
    public void FailedStorageDoesNotPublishDraftOrChangedEvent()
    {
        var library=Open();var editor=new PartAuthoringEditor(library);
        var draft=editor.NewPart();var count=library.GetAllParts().Count;var events=0;
        library.PartsChanged+=()=>events++;
        Directory.CreateDirectory(PathName+".tmp");
        Assert.That(()=>editor.Save(draft,true),Throws.Exception);
        Assert.That(library.GetAllParts().Count,Is.EqualTo(count));
        Assert.That(library.GetPartById(draft.Id.Value),Is.Null);
        Assert.That(events,Is.Zero);
    }

    [Test]
    public void MalformedExistingLibraryIsNotTreatedAsEmptyOrOverwritten()
    {
        File.WriteAllText(PathName,"{}");
        Assert.Throws<InvalidDataException>(()=>Open());
        Assert.That(File.ReadAllText(PathName),Is.EqualTo("{}"));
    }
}
