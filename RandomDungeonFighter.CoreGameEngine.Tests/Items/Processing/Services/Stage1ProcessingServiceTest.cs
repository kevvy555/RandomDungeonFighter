using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.Tests.Support;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Items.Processing.Services;

[TestFixture]
public sealed class Stage1ProcessingServiceTest
{
    private static ProcessedMaterialProps DefaultProps() =>
        new(7800, 100, 100, 50, 0, 0, 80, 10);

    private static MaterialInstance CreateIronOre(double massKg = 2.0) =>
        new(
            new DefinitionId("mat_iron_ore"),
            MaterialState.Solid,
            massKg,
            Volume: 0.001,
            Purity: 0.8,
            ProcessedTier: 0,
            ProcessingTag.None,
            DefaultProps(),
            Yield: 0.6);

    [Test]
    public void ValidateRequest_rejects_missing_force_for_mechanical_recipe()
    {
        var defs = StubDefinitions.CreateStore();
        var service = new Stage1ProcessingService();
        var request = new Stage1ProcessRequest(
            EntityId.New(),
            [CreateIronOre()],
            new DefinitionId("recipe_crush_iron_ore"));

        var validation = service.ValidateRequest(request, defs);

        Assert.That(validation.IsValid, Is.False);
        Assert.That(validation.ErrorMessage, Does.Contain("ForceSetting"));
    }

    [Test]
    public void Process_mechanical_success_when_force_meets_threshold()
    {
        var defs = StubDefinitions.CreateStore();
        var service = new Stage1ProcessingService();
        var request = new Stage1ProcessRequest(
            EntityId.New(),
            [CreateIronOre()],
            new DefinitionId("recipe_crush_iron_ore"),
            ForceSetting: 150.0,
            RandomSeed: 42);

        var result = service.Process(request, defs);

        Assert.Multiple(() =>
        {
            Assert.That(result.IsSuccess, Is.True);
            Assert.That(result.PrimaryOutput, Is.Not.Null);
            Assert.That(result.PrimaryOutput!.MaterialId.Value, Is.EqualTo("mat_iron_ore_powder"));
            Assert.That(result.PrimaryOutput.ProcessedTier, Is.EqualTo(1));
        });
    }

    [Test]
    public void Process_mechanical_preserves_input_when_force_too_low()
    {
        var defs = StubDefinitions.CreateStore();
        var service = new Stage1ProcessingService();
        var request = new Stage1ProcessRequest(
            EntityId.New(),
            [CreateIronOre()],
            new DefinitionId("recipe_crush_iron_ore"),
            ForceSetting: 10.0,
            RandomSeed: 7);

        var result = service.Process(request, defs);

        Assert.Multiple(() =>
        {
            Assert.That(result.InputPreserved, Is.True);
            Assert.That(result.PrimaryOutput, Is.Null);
            Assert.That(result.WarningMessages, Is.Not.Null.And.Not.Empty);
        });
    }

    [Test]
    public void PredictOutcome_returns_deterministic_metrics_without_magic()
    {
        var defs = StubDefinitions.CreateStore();
        var service = new Stage1ProcessingService();
        var request = new Stage1ProcessRequest(
            EntityId.New(),
            [CreateIronOre()],
            new DefinitionId("recipe_crush_iron_ore"),
            ForceSetting: 200.0);

        var metrics = service.PredictOutcome(request, defs);

        Assert.That(metrics, Is.Not.Null);
        Assert.That(metrics!.QualityFactor, Is.EqualTo(1.0).Within(1e-9));
    }
}
