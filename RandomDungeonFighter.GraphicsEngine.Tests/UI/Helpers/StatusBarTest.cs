using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Nez.UI;
using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;

namespace RandomDungeonFighter.GraphicsEngine.Tests.UI.Helpers;

[TestFixture]
public sealed class StatusBarTest
{
    private static LabelStyle UninitializedLabelStyle() =>
        (LabelStyle)RuntimeHelpers.GetUninitializedObject(typeof(LabelStyle))!;

    [Test]
    public void SetValue_clamps_ratio_and_updates_preferred_size()
    {
        var bar = new StatusBar(120f, 14f, Color.LimeGreen, UninitializedLabelStyle());

        bar.SetValue(1.5f).SetLabel("Stamina");

        Assert.Multiple(() =>
        {
            Assert.That(bar.PreferredWidth, Is.EqualTo(120f));
            Assert.That(bar.PreferredHeight, Is.EqualTo(14f));
        });
    }

    [Test]
    public void Fluent_setters_return_same_instance_for_chaining()
    {
        var bar = new StatusBar(Color.CornflowerBlue, UninitializedLabelStyle());

        Assert.That(bar.SetValue(0.5f), Is.SameAs(bar));
        Assert.That(bar.SetFlashing(true, Color.Red), Is.SameAs(bar));
        Assert.That(bar.SetFillColor(Color.Gold), Is.SameAs(bar));
        Assert.That(bar.SetShowLabel(false), Is.SameAs(bar));
    }
}
