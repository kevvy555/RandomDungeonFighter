using Microsoft.Xna.Framework;
using Nez;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class FloatingTextManagerTest
{
    [SetUp]
    public void SetUp() => Time.DeltaTime = 0f;

    [TearDown]
    public void TearDown() => Time.DeltaTime = 0f;

    [Test]
    public void Spawn_AlternatesDriftWhenNotSpecified()
    {
        var mgr = new FloatingTextManager();
        mgr.Spawn("A", Vector2.Zero, lifetime: 5f);
        mgr.Spawn("B", Vector2.Zero, lifetime: 5f);

        var entries = GetEntries(mgr);
        Assert.That(entries, Has.Count.EqualTo(2));
        Assert.That(entries[0].DriftLeft, Is.Not.EqualTo(entries[1].DriftLeft));
    }

    [Test]
    public void Spawn_ExplicitDrift_DoesNotToggleDefault()
    {
        var mgr = new FloatingTextManager();
        mgr.Spawn("A", Vector2.Zero, lifetime: 5f, driftLeft: true);
        mgr.Spawn("B", Vector2.Zero, lifetime: 5f, driftLeft: true);

        var entries = GetEntries(mgr);
        Assert.That(entries[0].DriftLeft, Is.True);
        Assert.That(entries[1].DriftLeft, Is.True);
    }

    [Test]
    public void Update_RemovesExpiredEntriesAndDriftsSurvivors()
    {
        var mgr = new FloatingTextManager();
        var start = new Vector2(10f, 20f);
        mgr.Spawn("Expire", start, lifetime: 0.1f, driftLeft: false);
        mgr.Spawn("Live", start, lifetime: 2f, driftLeft: true);

        Time.DeltaTime = 0.5f;
        mgr.Update();

        var entries = GetEntries(mgr);
        Assert.That(entries, Has.Count.EqualTo(1));
        Assert.That(entries[0].Text, Is.EqualTo("Live"));
        Assert.That(entries[0].Position.Y, Is.LessThan(start.Y));
        Assert.That(entries[0].Position.X, Is.LessThan(start.X));
    }

    [Test]
    public void Draw_NullFont_DoesNotThrow()
    {
        var mgr = new FloatingTextManager { Font = null };
        mgr.Spawn("X", Vector2.Zero);
        Assert.DoesNotThrow(() => mgr.Draw(null!));
    }

    private static List<FloatingTextEntry> GetEntries(FloatingTextManager mgr)
    {
        var field = typeof(FloatingTextManager).GetField("_entries",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        return (List<FloatingTextEntry>)field!.GetValue(mgr)!;
    }
}
