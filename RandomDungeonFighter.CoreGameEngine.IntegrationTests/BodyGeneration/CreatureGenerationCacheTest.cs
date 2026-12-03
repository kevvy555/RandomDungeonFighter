using RandomDungeonFighter.CoreGameEngine.BodyGeneration;
using RandomDungeonFighter.CoreGameEngine.BodyGeneration.Noise;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.BodyGeneration;

public sealed class CreatureGenerationCacheTest
{
    [Test]
    public void CacheIsBoundedAndEvictsLeastRecentlyUsed()
    {
        var cache=new CreatureGenerationCache<string>(s=>s.Length,2,10);
        var a=cache.GetOrCreate("a",()=>new string('a',4));
        cache.GetOrCreate("b",()=>new string('b',4));
        Assert.That(cache.GetOrCreate("a",()=>throw new InvalidOperationException()),Is.SameAs(a));
        cache.GetOrCreate("c",()=>new string('c',4));
        Assert.That(cache.Metrics.Entries,Is.EqualTo(2));
        Assert.That(cache.Metrics.Vertices,Is.EqualTo(8));
        Assert.That(cache.GetOrCreate("b",()=>"new"),Is.EqualTo("new"));
        cache.GetOrCreate("large",()=>new string('x',11));
        Assert.That(cache.Metrics.Vertices,Is.LessThanOrEqualTo(10));
        Assert.That(cache.Metrics.Hits,Is.EqualTo(1));
        cache.Clear();Assert.That(cache.Metrics.Entries,Is.Zero);
    }

    [Test]
    public void CanonicalKeysIncludeNoiseLayersAndSortTorsoDictionary()
    {
        var p=HumanoidMonsterPresets.Create("lava-daemon",new(42));
        var q=p with {Body=p.Body with {Torso=p.Body.Torso.Reverse().ToDictionary(v=>v.Key,v=>v.Value)}};
        string Key(HumanoidMonsterParameters v)=>CreatureGenerationKey.Humanoid(v,HeadLandmarks.Default,true);
        Assert.That(Key(p),Is.EqualTo(Key(q)));
        Assert.That(Key(p),Is.Not.EqualTo(Key(p with {Surface=p.Surface with {Noise=SurfaceNoiseSettings.Disabled}})));
        Assert.That(Key(p),Is.Not.EqualTo(Key(p with {Identity=new CreatureGenerationIdentity(43)})));
    }
}
