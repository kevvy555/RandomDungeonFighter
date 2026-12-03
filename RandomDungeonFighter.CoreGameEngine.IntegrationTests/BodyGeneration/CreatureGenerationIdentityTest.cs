using RandomDungeonFighter.CoreGameEngine.BodyGeneration;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class CreatureGenerationIdentityTest
{
    [Test]
    public void StreamsAreDeterministicIndependentAndVersioned()
    {
        var streams=Enum.GetValues<CreatureSeedStream>();
        var identity=new CreatureGenerationIdentity(42);
        var expected=streams.Select(identity.Seed).ToArray();
        Assert.That(expected.Distinct().Count(),Is.EqualTo(streams.Length));
        Assert.That(streams.Reverse().Select(new CreatureGenerationIdentity(42).Seed).Reverse(),Is.EqualTo(expected));
        Assert.That(streams.Select(new CreatureGenerationIdentity(43).Seed),Is.Not.EqualTo(expected));
        var overridden=identity with {Overrides=new CreatureSeedOverrides(Surface:123)};
        foreach(var stream in streams)
            Assert.That(overridden.Seed(stream),Is.EqualTo(stream==CreatureSeedStream.Surface?123:identity.Seed(stream)));
        Assert.That(new CreatureGenerationIdentity(int.MinValue).Seed(CreatureSeedStream.Surface),
            Is.EqualTo(new CreatureGenerationIdentity(int.MinValue).Seed(CreatureSeedStream.Surface)));
        Assert.Throws<ArgumentOutOfRangeException>(()=>(identity with {AlgorithmVersion=99}).Seed(CreatureSeedStream.Surface));
        Assert.Throws<ArgumentOutOfRangeException>(()=>identity.Seed((CreatureSeedStream)99));
    }
}
