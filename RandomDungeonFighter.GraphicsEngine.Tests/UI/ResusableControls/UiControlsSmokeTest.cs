using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using Nez.BitmapFonts;
using Nez.UI;
using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Tests.UI.ResusableControls;

[TestFixture]
public sealed class UiControlsSmokeTest
{
    private static SliderStyle UninitializedSliderStyle() =>
        (SliderStyle)RuntimeHelpers.GetUninitializedObject(typeof(SliderStyle))!;

    private static TextButtonStyle UninitializedButtonStyle() =>
        (TextButtonStyle)RuntimeHelpers.GetUninitializedObject(typeof(TextButtonStyle))!;

    private static BitmapFont UninitializedFont() =>
        (BitmapFont)RuntimeHelpers.GetUninitializedObject(typeof(BitmapFont))!;

    [Test]
    public void FancyLabel_text_property_round_trip()
    {
        var label = new FancyLabel("Hello", UninitializedFont(), Color.White, Color.Black, Vector2.One);
        label.SetText("World");
        Assert.That(label.GetText(), Is.EqualTo("World"));
    }
}
