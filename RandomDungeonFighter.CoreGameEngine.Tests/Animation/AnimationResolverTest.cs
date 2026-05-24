using RandomDungeonFighter.CoreGameEngine.Animation;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Animation;

[TestFixture]
public sealed class AnimationResolverTest
{
    [Test]
    public void ResolveFinalPose_empty_layers_returns_empty_pose()
    {
        var sut = new AnimationResolver();
        var pose = sut.ResolveFinalPose();
        Assert.That(pose.AllPoses, Is.Empty);
    }

    [Test]
    public void AddLayer_and_RemoveLayer_manage_layers()
    {
        var sut = new AnimationResolver();
        var clip = new AnimationClip
        {
            ClipId = "idle",
            DurationSeconds = 1f,
            IsLooping = true
        };
        sut.AddLayer(new AnimationLayer
        {
            LayerId = "base",
            Priority = 0,
            Clip = clip,
            Weight = 1f
        });

        Assert.That(sut.Layers, Has.Count.EqualTo(1));
        Assert.That(sut.RemoveLayer("base"), Is.True);
        Assert.That(sut.Layers, Is.Empty);
    }

    [Test]
    public void TryGetLayer_returns_added_layer()
    {
        var sut = new AnimationResolver();
        var clip = new AnimationClip { ClipId = "walk", DurationSeconds = 2f, IsLooping = false };
        var layer = new AnimationLayer { LayerId = "locomotion", Priority = 5, Clip = clip };
        sut.AddLayer(layer);

        Assert.That(sut.TryGetLayer("locomotion", out var found), Is.True);
        Assert.That(found!.LayerId, Is.EqualTo("locomotion"));
    }
}
