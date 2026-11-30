using RandomDungeonFighter.Godot.UI.Screens;

namespace RandomDungeonFighter.Godot.Tests.Screens;

public sealed class ProcessingDebugStateTest
{
    [Test]
    public void IndividualAndMasterModesMatchLegacyDiagnosticLabel()
    {
        var state = new ProcessingDebugState();
        Assert.That(state.Description, Is.EqualTo("DEBUG: Main, Inventory, Queue, Selected, Controls, Output, Resources"));
        Assert.That(state.Apply(2), Is.True);
        Assert.That(state.Description, Does.Not.Contain("Inventory"));
        Assert.That(state.Apply(8), Is.True);
        Assert.That(state.Description, Does.Contain("Inventory"));
        Assert.That(state.Apply(8), Is.True);
        Assert.That(state.Description, Is.EqualTo("DEBUG: "));
        Assert.That(state.Apply(9), Is.True);
        Assert.That(state.Description, Is.EqualTo("DEBUG: "));
        Assert.That(state.Apply(10), Is.False);
    }
}
