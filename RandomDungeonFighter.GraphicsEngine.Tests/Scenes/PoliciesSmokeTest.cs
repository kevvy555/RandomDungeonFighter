using RandomDungeonFighter.GraphicsEngine;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Rendering.Animation.ClipFactories;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Arena;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes;

[TestFixture]
public sealed class PoliciesSmokeTest
{
    [Test]
    public void All_policy_entry_points_are_callable()
    {
        Assert.That(EmptyScenePolicy.BackgroundColor.R, Is.EqualTo(45));
        Assert.That(SaveGameScenePolicy.FormatSaveNotificationText(true), Does.Contain("Saved"));
        Assert.That(DungeonGameSceneBootstrapPolicy.HudRenderLayer, Is.EqualTo(999));
        Assert.That(ItemRendererPolicy.ShouldSkipItemBake(null, 0), Is.True);
        Assert.That(BloodPoolGeometryPolicy.ComputeMaxRadiusTiles(1.0), Is.GreaterThan(0f));
        Assert.That(SeveredLimbTravelPolicy.ComputeTravelT(0.5f, 1f), Is.EqualTo(0.5f).Within(1e-4f));
        Assert.That(SwingClipFactoryPolicy.ResolveAttackDurationMultiplier(AttackId.Whirl), Is.GreaterThan(1f));
        Assert.That(CompactCombatConditionPanelPolicy.ComputePanelViewportHeight(1080f), Is.GreaterThan(300f));
        Assert.That(ArenaSetupScenePolicy.BuildToggleKey(BodyPartType.Head, null, "Cloth"), Is.Not.Empty);
        Assert.That(AssemblyCanvasScenePolicy.CanAttemptDeletePart(null, new EntityId(Guid.Empty)), Is.False);
        Assert.That(GameBootstrapPolicy.ClampVolume(2f), Is.EqualTo(1f));
    }
}
