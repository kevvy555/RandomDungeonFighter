using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class ItemRendererPolicyTest
{
    [Test]
    public void ShouldSkipItemBake_when_null_or_no_parts()
    {
        Assert.That(ItemRendererPolicy.ShouldSkipItemBake(null, 1), Is.True);
        Assert.That(ItemRendererPolicy.ShouldSkipItemBake(new object(), 0), Is.True);
        Assert.That(ItemRendererPolicy.ShouldSkipItemBake(new object(), 2), Is.False);
    }

    [Test]
    public void ShouldSkipPartBake_requires_part_and_definition()
    {
        Assert.That(ItemRendererPolicy.ShouldSkipPartBake(null, true), Is.True);
        Assert.That(ItemRendererPolicy.ShouldSkipPartBake(new object(), false), Is.True);
        Assert.That(ItemRendererPolicy.ShouldSkipPartBake(new object(), true), Is.False);
    }

    [Test]
    public void ShouldDisposeEmptyBake_when_nothing_drawn()
    {
        Assert.That(ItemRendererPolicy.ShouldDisposeEmptyBake(0), Is.True);
        Assert.That(ItemRendererPolicy.ShouldDisposeEmptyBake(1), Is.False);
    }
}
