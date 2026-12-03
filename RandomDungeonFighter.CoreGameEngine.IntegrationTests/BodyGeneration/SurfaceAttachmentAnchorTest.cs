using System.Numerics;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class SurfaceAttachmentAnchorTest
{
    [Test]
    public void DigitAnchorUsesDisplacedPositionAndInheritedSkinWeights()
    {
        var body=new UpperBodyModel().Generate(UpperBodyParameters.Neutral with {Lower=LowerBodyParameters.Neutral});
        var g=CreatureGeometry.FromHumanoid(body);
        var displaced=CreatureSurfaceBaker.Bake(g,new SurfaceNoiseSettings(true,
            [new("*",new SurfaceNoiseFieldSettings(12),.006f)],false)).Geometry;
        var part=displaced.Section((int)BodySectionId.LeftHand);
        var tip=part.DigitTips.First();
        var anchor=new SurfaceAttachmentAnchor(part.Name,tip).Resolve(displaced);
        Assert.That(anchor.Position,Is.EqualTo(part.Mesh.Vertices[tip]));
        Assert.That(anchor.Weight,Is.SameAs(part.Weights[tip]));
        var skin=displaced.Skeleton.SkinMatrices(UpperBodyPose.Preset(UpperBodyPosePreset.Flex).IndexedRotations(displaced.Skeleton));
        Assert.That(anchor.PosedPosition(skin),Is.EqualTo(part.Weights[tip].Position(part.Mesh.Vertices[tip],skin)));
        Assert.Throws<ArgumentOutOfRangeException>(()=>new SurfaceAttachmentAnchor(part.Name,-1).Resolve(displaced));
    }
}
