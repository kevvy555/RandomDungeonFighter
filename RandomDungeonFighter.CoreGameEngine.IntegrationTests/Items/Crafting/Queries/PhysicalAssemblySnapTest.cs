using System.Numerics;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Crafting.Queries;

public sealed class PhysicalAssemblySnapTest
{
    [Test]
    public void AnchorPositionIncludesDepthScaleAndXAxisRotation()
    {
        var t=new Transform3D(1,2,3,0,1,1,2,RotationXDeg:90);
        var p=PhysicalAssemblySnap.AnchorPosition(t,new AnchorVisualDef(0,0,LocalZ:2));
        Assert.That(p.X,Is.EqualTo(1).Within(.001));
        Assert.That(p.Y,Is.EqualTo(-2).Within(.001));
        Assert.That(p.Z,Is.EqualTo(3).Within(.001));
    }

    [Test]
    public void ThreeAxisTransformSurvivesBothItemMappingsAndPlanarEdit()
    {
        var t=new Transform3D(1,2,3,45,1,2,3,20,30);
        var part=Part("test",t);
        Assert.That(part.ToDto().ToDomain().Transform,Is.EqualTo(t));
        var serializer=new ItemSerializer();
        Assert.That(serializer.FromDto(serializer.ToDto(part)).Transform,Is.EqualTo(t));
        part.Transform2D=new Transform2D(5,6,15,1,1);
        Assert.That(part.Transform.RotationXDeg,Is.EqualTo(20));
        Assert.That(part.Transform.RotationYDeg,Is.EqualTo(30));
        Assert.That(part.Transform.Z,Is.EqualTo(3));
    }

    [Test]
    public void SnapUsesActualDepthAndAlignsSelectedAnchorWithoutMutatingDraft()
    {
        var directory=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        try
        {
            var library=new StubPartDefinitionService(new PartLibraryStorage(Path.Combine(directory,"parts.json")),true);
            var editor=new PartAuthoringEditor(library);
            var p=editor.NewPart() with{DefaultWidth=4,DefaultHeight=4,DefaultDepth=4};
            p=p with{Anchors=new[]{PartAuthoringEditor.NewAnchor(p,AnchorKind.Major,.5,.5,1)}};
            editor.Save(p,true);
            var c=editor.NewPart() with{DefaultWidth=4,DefaultHeight=4,DefaultDepth=4};
            c=c with{Anchors=new[]{PartAuthoringEditor.NewAnchor(c,AnchorKind.Major,.5,.5,0)}};
            editor.Save(c,true);
            var defs=new GameDefinitionStore(new GameDefinitionsDocument(),library);
            var parent=Part(p.Id.Value,Transform3D.Identity);
            var child=Part(c.Id.Value,Transform3D.Identity with{Z=10});
            var item=new ItemInstance(new SchemaVersion(1),defs.DefinitionVersion,EntityId.New(),parent.PartId);
            item.Parts.Add(parent.PartId,parent);item.Parts.Add(child.PartId,child);
            var ctx=new ValidationContext(GameMode.PvE,defs.DefinitionVersion,defs.Limits,ValidationScope.Assembly);
            var service=new PhysicalAssemblySnap(new AssemblyQueryService());
            Assert.That(service.Find(item,child.PartId,AnchorKind.Major,1,defs,ctx),Is.Empty);
            child.Transform=child.Transform with{Z=4.5};
            var before=child.Transform;
            var result=service.Find(item,child.PartId,AnchorKind.Major,1,defs,ctx).Single();
            Assert.That(result.SnappedTransform.Z,Is.EqualTo(4).Within(.001));
            Assert.That(result.Distance,Is.EqualTo(.5).Within(.001));
            Assert.That(child.Transform,Is.EqualTo(before));
            Assert.That(item.Connections,Is.Empty);
        }
        finally { if(Directory.Exists(directory))Directory.Delete(directory,true); }
    }

    private static ItemPartComponent Part(string definition,Transform3D transform)=>
        new(EntityId.New(),new DefinitionId(definition),new DefinitionId("iron"),50,50,
            transform,new DurabilityState(1),new InstabilityState(0),4,4,4);
}
