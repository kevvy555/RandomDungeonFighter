using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class HumanoidAnatomyTest
{
    [Test]
    public void HumanDefaultAndIndependentFantasyTopologyAreValidated()
    {
        var human=HumanoidAnatomy.Human;
        Assert.DoesNotThrow(human.Validate);
        Assert.That(human.Left,Is.EqualTo(new HumanoidLimbTopology(5,HumanoidStance.Plantigrade,HumanoidFootForm.Toes)));
        var alternate=human.Left with {HandDigits=3,Stance=HumanoidStance.Digitigrade,Foot=HumanoidFootForm.Hoof};
        var fantasy=HumanoidAnatomy.Fantasy with {Left=alternate};
        Assert.DoesNotThrow(fantasy.Validate);
        Assert.That(fantasy.Right,Is.EqualTo(human.Right));
        Assert.Throws<ArgumentException>(()=>(human with {Left=alternate}).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(()=>(fantasy with {Left=alternate with {HandDigits=2}}).Validate());
        Assert.Throws<ArgumentOutOfRangeException>(()=>(fantasy with {Left=alternate with {Stance=(HumanoidStance)99}}).Validate());
    }
}
