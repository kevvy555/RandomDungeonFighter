using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.GraphicsEngine.Services.World.Pickup;
using RandomDungeonFighter.GraphicsEngine.UI.Helpers;
using RandomDungeonFighter.GraphicsEngine.UI.ResusableControls;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.World.Pickup;

[TestFixture]
public sealed class PickupChoiceCoordinatorTest
{
    private sealed class StubPickupProvider : IPickupChoiceProvider
    {
        private readonly IReadOnlyList<PickupChoiceEntry> _entries;
        private readonly PickupChoiceResult _pickupResult;

        public StubPickupProvider(IReadOnlyList<PickupChoiceEntry> entries, PickupChoiceResult pickupResult)
        {
            _entries = entries;
            _pickupResult = pickupResult;
        }

        public bool TryBuildMenu(PickupChoiceContext context, out PickupChoiceMenu menu)
        {
            menu = new PickupChoiceMenu(_entries, "Loot");
            return _entries.Count > 0;
        }

        public PickupChoiceResult TryPickupEntry(PickupChoiceContext context, PickupChoiceEntry entry) =>
            _pickupResult;
    }

    private static PickupChoiceCoordinator CreateCoordinator(
        IEnumerable<KeyValuePair<PickupClickTargetKind, IPickupChoiceProvider>> providers,
        List<string> messages)
    {
        var popup = (MultiItemPickupPopup)RuntimeHelpers.GetUninitializedObject(typeof(MultiItemPickupPopup))!;
        return new PickupChoiceCoordinator(popup, messages.Add, providers);
    }

    [Test]
    public void TryHandleClick_UnknownKind_ReturnsFalse()
    {
        var messages = new List<string>();
        var coordinator = CreateCoordinator([], messages);
        var target = new PickupClickTarget(PickupClickTargetKind.PlacedItem, 0);

        Assert.That(coordinator.TryHandleClick(target, DummyContext(), Vector2.Zero), Is.False);
        Assert.That(messages, Is.Empty);
    }

    [Test]
    public void TryHandleClick_EmptyMenu_ReturnsFalse()
    {
        var messages = new List<string>();
        var providers = new[]
        {
            new KeyValuePair<PickupClickTargetKind, IPickupChoiceProvider>(
                PickupClickTargetKind.Corpse,
                new StubPickupProvider([], PickupChoiceResult.Succeeded("unused")))
        };
        var coordinator = CreateCoordinator(providers, messages);
        var target = new PickupClickTarget(PickupClickTargetKind.Corpse, 0);

        Assert.That(coordinator.TryHandleClick(target, DummyContext(), Vector2.Zero), Is.False);
    }

    [Test]
    public void TryHandleClick_SingleEntry_PicksUpImmediatelyAndShowsMessage()
    {
        var messages = new List<string>();
        var entry = new PickupChoiceEntry("key-1", "Rusty Key");
        var providers = new[]
        {
            new KeyValuePair<PickupClickTargetKind, IPickupChoiceProvider>(
                PickupClickTargetKind.Corpse,
                new StubPickupProvider([entry], PickupChoiceResult.Succeeded("Picked up key.")))
        };
        var coordinator = CreateCoordinator(providers, messages);
        var target = new PickupClickTarget(PickupClickTargetKind.Corpse, 0);

        Assert.That(coordinator.TryHandleClick(target, DummyContext(), new Vector2(10, 20)), Is.True);
        Assert.That(messages, Is.EqualTo(["Picked up key."]));
        Assert.That(coordinator.IsPopupOpen, Is.False);
    }

    [Test]
    public void TryHandleClick_SingleEntryEmptyMessage_DoesNotEnqueueMessage()
    {
        var messages = new List<string>();
        var entry = new PickupChoiceEntry("chunk-1", "Stone chunk");
        var providers = new[]
        {
            new KeyValuePair<PickupClickTargetKind, IPickupChoiceProvider>(
                PickupClickTargetKind.Corpse,
                new StubPickupProvider([entry], PickupChoiceResult.Succeeded("")))
        };
        var coordinator = CreateCoordinator(providers, messages);

        Assert.That(
            coordinator.TryHandleClick(new PickupClickTarget(PickupClickTargetKind.Corpse, 0), DummyContext(), Vector2.Zero),
            Is.True);
        Assert.That(messages, Is.Empty);
    }

    [Test]
    public void IsPopupOpen_WithoutStage_IsFalse()
    {
        var coordinator = CreateCoordinator([], new List<string>());
        Assert.That(coordinator.IsPopupOpen, Is.False);
    }

    private static PickupChoiceContext DummyContext() =>
        new()
        {
            Character = null,
            CharacterService = null!,
            ItemPickup = null!
        };
}
