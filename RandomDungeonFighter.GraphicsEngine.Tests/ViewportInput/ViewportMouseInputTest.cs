using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Services.GameInput;

namespace RandomDungeonFighter.GraphicsEngine.Tests.ViewportInput;

[TestFixture]
public sealed class ViewportMouseInputTest
{
    [Test]
    public void TryRemapClientMouseToViewport_ReturnsFalse_WhenScaleIsOne()
    {
        var changed = ViewportMouseInput.TryRemapClientMouseToViewport(
            100, 200, 1920, 1000, 1920, 1000, out var x, out var y);
        Assert.That(changed, Is.False);
        Assert.That(x, Is.EqualTo(100));
        Assert.That(y, Is.EqualTo(200));
    }

    [Test]
    public void TryRemapClientMouseToViewport_ScalesMouseWhenClientSmallerThanViewport()
    {
        var changed = ViewportMouseInput.TryRemapClientMouseToViewport(
            640, 360, 1280, 720, 1920, 1000, out var x, out var y);
        Assert.That(changed, Is.True);
        Assert.That(x, Is.EqualTo(960));
        Assert.That(y, Is.EqualTo(500));
    }

    [Test]
    public void TryRemapClientMouseToViewport_ClampsToViewport()
    {
        var changed = ViewportMouseInput.TryRemapClientMouseToViewport(
            2000, 2000, 1000, 1000, 800, 600, out var x, out var y);
        Assert.That(changed, Is.True);
        Assert.That(x, Is.EqualTo(799));
        Assert.That(y, Is.EqualTo(599));
    }
}
