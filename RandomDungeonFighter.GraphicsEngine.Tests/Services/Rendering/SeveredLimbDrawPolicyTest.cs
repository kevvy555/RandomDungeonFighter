using Microsoft.Xna.Framework;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class SeveredLimbDrawPolicyTest
{
    [Test]
    public void GetPartColor_HeadDiffersFromTorso()
    {
        var head = SeveredLimbDrawPolicy.GetPartColor(BodyPartType.Head);
        var torso = SeveredLimbDrawPolicy.GetPartColor(BodyPartType.Torso);
        Assert.That(head, Is.Not.EqualTo(torso));
        Assert.That(head.A, Is.EqualTo(255));
    }

    [Test]
    public void GetPartColor_UnknownPartType_UsesFallback()
    {
        var color = SeveredLimbDrawPolicy.GetPartColor((BodyPartType)999);
        Assert.That(color, Is.EqualTo(new Color(140, 60, 60)));
    }
}
