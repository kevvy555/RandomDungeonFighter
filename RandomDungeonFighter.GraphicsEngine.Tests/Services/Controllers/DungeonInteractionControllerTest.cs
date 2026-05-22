using NUnit.Framework;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Controllers;

[TestFixture]
public sealed class DungeonInteractionControllerTest
{
    [TestCase(false, true, false, false, false)]
    [TestCase(true, true, false, false, false)]
    [TestCase(false, true, false, true, true)]
    [TestCase(false, true, true, true, false)]
    [TestCase(false, false, false, true, false)]
    public void ShouldRouteShiftRightClickToInspect_matches_shift_and_click_guards(
        bool doorClicked,
        bool isNewRightClick,
        bool isOverHud,
        bool shiftHeld,
        bool expected)
    {
        Assert.That(
            DungeonInteractionController.ShouldRouteShiftRightClickToInspect(
                doorClicked, isNewRightClick, isOverHud, shiftHeld),
            Is.EqualTo(expected));
    }

    [TestCase(false, true, false, false, true, true)]
    [TestCase(false, true, false, true, true, false)]
    [TestCase(false, true, false, false, false, false)]
    [TestCase(true, true, false, false, true, false)]
    public void ShouldRouteRightClickToPickup_requires_no_shift_and_targets(
        bool doorClicked,
        bool isNewRightClick,
        bool isOverHud,
        bool shiftHeld,
        bool hasPickupTargets,
        bool expected)
    {
        Assert.That(
            DungeonInteractionController.ShouldRouteRightClickToPickup(
                doorClicked, isNewRightClick, isOverHud, shiftHeld, hasPickupTargets),
            Is.EqualTo(expected));
    }
}
