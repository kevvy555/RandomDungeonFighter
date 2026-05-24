using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes;

[TestFixture]
public sealed class GameBootstrapPolicyTest
{
    [TestCase(false, false, false)]
    [TestCase(true, false, true)]
    [TestCase(false, true, true)]
    [TestCase(true, true, true)]
    public void HasContinueSave_reflects_either_storage_format(bool split, bool legacy, bool expected)
    {
        Assert.That(GameBootstrapPolicy.HasContinueSave(split, legacy), Is.EqualTo(expected));
    }

    [Test]
    public void ResolveContinueLoad_prefers_split_when_loaded()
    {
        var outcome = GameBootstrapPolicy.ResolveContinueLoad(
            splitSaveLoaded: true,
            splitSaveFilesExist: true,
            legacySaveLoaded: true);

        Assert.That(outcome, Is.EqualTo(GameBootstrapPolicy.ContinueLoadOutcome.SuccessFromSplit));
    }

    [Test]
    public void ResolveContinueLoad_uses_legacy_when_no_split_files()
    {
        Assert.That(
            GameBootstrapPolicy.ResolveContinueLoad(true, false, false),
            Is.EqualTo(GameBootstrapPolicy.ContinueLoadOutcome.SuccessFromSplit));

        Assert.That(
            GameBootstrapPolicy.ResolveContinueLoad(false, false, true),
            Is.EqualTo(GameBootstrapPolicy.ContinueLoadOutcome.SuccessFromLegacy));

        Assert.That(
            GameBootstrapPolicy.ResolveContinueLoad(false, false, false),
            Is.EqualTo(GameBootstrapPolicy.ContinueLoadOutcome.NoLegacySaveFound));
    }

    [Test]
    public void ResolveContinueLoad_reports_unloadable_split_pair()
    {
        Assert.That(
            GameBootstrapPolicy.ResolveContinueLoad(false, true, false),
            Is.EqualTo(GameBootstrapPolicy.ContinueLoadOutcome.SplitFilesPresentButUnloadable));
    }

    [Test]
    public void ResolveSinglePlayerCharacterId_uses_current_or_new()
    {
        var existing = EntityId.New();
        Assert.That(
            GameBootstrapPolicy.ResolveSinglePlayerCharacterId(existing),
            Is.EqualTo(existing));

        var created = GameBootstrapPolicy.ResolveSinglePlayerCharacterId(null);
        Assert.That(created, Is.Not.EqualTo(default(EntityId)));
    }

    [TestCase(true, false)]
    [TestCase(false, true)]
    public void ShouldAbortArenaFightToSetup_when_roster_missing(bool found, bool expectedAbort)
    {
        Assert.That(GameBootstrapPolicy.ShouldAbortArenaFightToSetup(found), Is.EqualTo(expectedAbort));
    }
}
