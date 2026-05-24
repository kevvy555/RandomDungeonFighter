using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Services.World.Pickup;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Handlers;

[TestFixture]
public sealed class ItemPickupHandlerTest
{
    [Test]
    public void EvaluatePickupAttemptResult_Unhandled_ReturnsFalse()
    {
        var attempt = new WorldPickupAttempt(false, false, "", null);
        Assert.That(
            ItemPickupHandler.EvaluatePickupAttemptResult(attempt, PickupClickTargetKind.PlacedItem),
            Is.False);
    }

    [Test]
    public void EvaluatePickupAttemptResult_SuccessWithMessage_ReturnsTrueAndInvokesShowMessage()
    {
        var messages = new List<string>();
        var attempt = new WorldPickupAttempt(true, true, "Picked up sword.", EntityId.New());
        var result = ItemPickupHandler.EvaluatePickupAttemptResult(
            attempt,
            PickupClickTargetKind.PlacedItem,
            messages.Add);

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(messages, Is.EqualTo(["Picked up sword."]));
        });
    }

    [Test]
    public void EvaluatePickupAttemptResult_InvalidPlacedItemMessage_ReturnsTrueEvenWhenNotSuccessful()
    {
        var attempt = new WorldPickupAttempt(true, false, PickupResult.InvalidItem.Message, null);
        Assert.That(
            ItemPickupHandler.EvaluatePickupAttemptResult(attempt, PickupClickTargetKind.PlacedItem),
            Is.True);
    }

    [Test]
    public void EvaluatePickupAttemptResult_CorpseMultiLine_UsesOffsetCallbackPerLine()
    {
        var lines = new List<string>();
        var attempt = new WorldPickupAttempt(true, true, "Line one\nLine two", null);
        var result = ItemPickupHandler.EvaluatePickupAttemptResult(
            attempt,
            PickupClickTargetKind.Corpse,
            showMessageOffset: (line, index) => lines.Add($"{index}:{line}"));

        Assert.Multiple(() =>
        {
            Assert.That(result, Is.True);
            Assert.That(lines, Is.EqualTo(["0:Line one", "1:Line two"]));
        });
    }

    [Test]
    public void EvaluatePickupAttemptResult_FailedNonCorpse_ReturnsFalse()
    {
        var attempt = new WorldPickupAttempt(true, false, "Too heavy.", null);
        Assert.That(
            ItemPickupHandler.EvaluatePickupAttemptResult(attempt, PickupClickTargetKind.ResourceChunk),
            Is.False);
    }
}
