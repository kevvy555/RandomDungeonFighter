using Microsoft.Xna.Framework;
using Nez.UI;
using NUnit.Framework;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class TextButtonStyleCloneTest
{
    [Test]
    public void Clone_ProducesIndependentUpDrawable()
    {
        var original = TextButtonStyle.Create(Color.Red, Color.Green, Color.Blue);
        var copy = original.Clone();
        copy.Up = new PrimitiveDrawable(Color.Yellow);

        Assert.That(ReferenceEquals(original.Up, copy.Up), Is.False);
    }
}
