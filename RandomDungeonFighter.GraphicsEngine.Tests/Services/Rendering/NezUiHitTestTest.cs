using Nez.UI;
using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class NezUiHitTestTest
{
    [Test]
    public void IsDescendantOf_ReturnsTrue_WhenAncestorAppearsOnParentChain()
    {
        var root = new Table();
        var mid = new Table();
        var leaf = new Table();
        root.Add(mid);
        mid.Add(leaf);

        Assert.That(NezUiHitTest.IsDescendantOf(leaf, root), Is.True);
        Assert.That(NezUiHitTest.IsDescendantOf(mid, root), Is.True);
    }

    [Test]
    public void IsDescendantOf_ReturnsFalse_WhenHitIsNotUnderAncestor()
    {
        var root = new Table();
        var other = new Table();
        var leaf = new Table();
        root.Add(leaf);

        Assert.That(NezUiHitTest.IsDescendantOf(leaf, other), Is.False);
        Assert.That(NezUiHitTest.IsDescendantOf(root, leaf), Is.False);
    }

    [Test]
    public void IsDescendantOf_ReturnsFalse_WhenAncestorIsNull()
    {
        var leaf = new Table();
        Assert.That(NezUiHitTest.IsDescendantOf(leaf, null), Is.False);
    }
}
