using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Animation;

[TestFixture]
public sealed class SimpleGroundContactProviderTest
{
    private static readonly SimpleGroundContactProvider GroundedProvider  = new(() => false);
    private static readonly SimpleGroundContactProvider AirborneProvider  = new(() => true);

    private static List<LegElevationSample> Samples(float left, float right) =>
        [new(0, left), new(1, right)];

    // ── Airborne ─────────────────────────────────────────────────────────────

    [Test]
    public void GetGroundContact_WhenAirborne_ReturnsFullyAirborne()
    {
        var contact = AirborneProvider.GetGroundContact(Samples(0f, 0f));

        Assert.That(contact.IsAirborne, Is.True);
        Assert.That(contact.LeftLegState,  Is.EqualTo(LegPlantState.Airborne));
        Assert.That(contact.RightLegState, Is.EqualTo(LegPlantState.Airborne));
    }

    [Test]
    public void GetGroundContact_WhenAirborne_EmptySamples_ReturnsFullyAirborne()
    {
        var contact = AirborneProvider.GetGroundContact([]);

        Assert.That(contact.IsAirborne, Is.True);
    }

    // ── Grounded legs ─────────────────────────────────────────────────────────

    [Test]
    public void GetGroundContact_BothLegsNearRest_BothPlanted()
    {
        // Elevation near 0 → at rest → planted.
        var contact = GroundedProvider.GetGroundContact(Samples(0.1f, -0.1f));

        Assert.That(contact.LeftLegState,  Is.EqualTo(LegPlantState.Planted));
        Assert.That(contact.RightLegState, Is.EqualTo(LegPlantState.Planted));
        Assert.That(contact.IsFullyGrounded, Is.True);
    }

    [Test]
    public void GetGroundContact_BothLegsHighlyElevated_BothLifted()
    {
        // Elevation > threshold → lifted.
        var contact = GroundedProvider.GetGroundContact(Samples(1.0f, -1.0f));

        Assert.That(contact.LeftLegState,  Is.EqualTo(LegPlantState.Lifted));
        Assert.That(contact.RightLegState, Is.EqualTo(LegPlantState.Lifted));
        Assert.That(contact.IsFullyGrounded, Is.False);
    }

    [Test]
    public void GetGroundContact_OneLeftLegLifted_OtherPlanted()
    {
        var contact = GroundedProvider.GetGroundContact(Samples(1.0f, 0.1f));

        Assert.That(contact.LeftLegState,  Is.EqualTo(LegPlantState.Lifted));
        Assert.That(contact.RightLegState, Is.EqualTo(LegPlantState.Planted));
    }

    [Test]
    public void GetGroundContact_OneRightLegLifted_OtherPlanted()
    {
        var contact = GroundedProvider.GetGroundContact(Samples(0.05f, 0.9f));

        Assert.That(contact.LeftLegState,  Is.EqualTo(LegPlantState.Planted));
        Assert.That(contact.RightLegState, Is.EqualTo(LegPlantState.Lifted));
    }

    // ── Threshold boundary ───────────────────────────────────────────────────

    [Test]
    public void GetGroundContact_ElevationBelowThreshold_IsPlanted()
    {
        // 0.29 is just below the 0.30 threshold
        var contact = GroundedProvider.GetGroundContact(Samples(0.29f, 0f));

        Assert.That(contact.LeftLegState, Is.EqualTo(LegPlantState.Planted));
    }

    [Test]
    public void GetGroundContact_ElevationAboveThreshold_IsLifted()
    {
        // 0.31 is just above the 0.30 threshold
        var contact = GroundedProvider.GetGroundContact(Samples(0.31f, 0f));

        Assert.That(contact.LeftLegState, Is.EqualTo(LegPlantState.Lifted));
    }

    // ── Missing samples ──────────────────────────────────────────────────────

    [Test]
    public void GetGroundContact_EmptySamples_BothPlanted()
    {
        // No elevation data → assume all grounded (conservative default).
        var contact = GroundedProvider.GetGroundContact([]);

        Assert.That(contact.LeftLegState,  Is.EqualTo(LegPlantState.Planted));
        Assert.That(contact.RightLegState, Is.EqualTo(LegPlantState.Planted));
    }

    [Test]
    public void GetGroundContact_OnlyLeftSample_RightIsPlanted()
    {
        var contact = GroundedProvider.GetGroundContact([new LegElevationSample(0, 1.0f)]);

        Assert.That(contact.LeftLegState,  Is.EqualTo(LegPlantState.Lifted));
        Assert.That(contact.RightLegState, Is.EqualTo(LegPlantState.Planted));
    }

    [Test]
    public void GetGroundContact_OnlyRightSample_LeftIsPlanted()
    {
        var contact = GroundedProvider.GetGroundContact([new LegElevationSample(1, 1.0f)]);

        Assert.That(contact.LeftLegState,  Is.EqualTo(LegPlantState.Planted));
        Assert.That(contact.RightLegState, Is.EqualTo(LegPlantState.Lifted));
    }

    // ── GetLegState helper ───────────────────────────────────────────────────

    [Test]
    public void GroundContactInfo_GetLegState_SideIndex0_ReturnsLeftLegState()
    {
        var contact = GroundedProvider.GetGroundContact(Samples(1.0f, 0.1f));
        Assert.That(contact.GetLegState(0), Is.EqualTo(contact.LeftLegState));
    }

    [Test]
    public void GroundContactInfo_GetLegState_SideIndex1_ReturnsRightLegState()
    {
        var contact = GroundedProvider.GetGroundContact(Samples(0.1f, 1.0f));
        Assert.That(contact.GetLegState(1), Is.EqualTo(contact.RightLegState));
    }
}
