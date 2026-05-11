using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Processing.Services;

[TestFixture]
public sealed class MaterialQualityCalculatorTest
{
    // ── ComputeQualityScore ──────────────────────────────────────

    [Test]
    public void ComputeQualityScore_allPropertiesAtMax_returnsOne()
    {
        var props = new ProcessedMaterialProps(100, 100, 100, 100, 100, 100, 100, 0);
        var score = MaterialQualityCalculator.ComputeQualityScore(props);

        Assert.That(score, Is.EqualTo(1.0).Within(0.001));
    }

    [Test]
    public void ComputeQualityScore_allPropertiesAtZero_returnsZero()
    {
        var props = new ProcessedMaterialProps(0, 0, 0, 0, 0, 0, 0, 0);
        var score = MaterialQualityCalculator.ComputeQualityScore(props);

        Assert.That(score, Is.EqualTo(0.0).Within(0.001));
    }

    [Test]
    public void ComputeQualityScore_resultClamped_between0And1()
    {
        // Properties above max (200 > 100) should clamp to 1.0
        var props = new ProcessedMaterialProps(200, 200, 200, 200, 200, 200, 200, 0);
        var score = MaterialQualityCalculator.ComputeQualityScore(props);

        Assert.That(score, Is.GreaterThanOrEqualTo(0.0));
        Assert.That(score, Is.LessThanOrEqualTo(1.0));
    }

    [Test]
    public void ComputeQualityScore_higherPropertiesYieldHigherScore()
    {
        var low = new ProcessedMaterialProps(10, 10, 10, 10, 10, 10, 10, 0);
        var high = new ProcessedMaterialProps(90, 90, 90, 90, 90, 90, 90, 0);

        Assert.That(
            MaterialQualityCalculator.ComputeQualityScore(high),
            Is.GreaterThan(MaterialQualityCalculator.ComputeQualityScore(low)));
    }

    [Test]
    public void ComputeQualityScore_defaultWeightsNormalize_usedWhenNull()
    {
        var props = new ProcessedMaterialProps(50, 50, 50, 50, 50, 50, 50, 0);
        var score = MaterialQualityCalculator.ComputeQualityScore(props, weights: null);

        // Each normalized component = 0.5, weight sum = 1.0 -> expected score ~= 0.5
        Assert.That(score, Is.EqualTo(0.5).Within(0.01));
    }

    // ── QualityWeights.IsNormalized ──────────────────────────────

    [Test]
    public void QualityWeights_default_isNormalized()
    {
        var weights = MaterialQualityCalculator.QualityWeights.Default;
        Assert.That(weights.IsNormalized, Is.True);
    }

    [Test]
    public void QualityWeights_customUnnormalized_isNotNormalized()
    {
        var weights = new MaterialQualityCalculator.QualityWeights(
            StructuralStrengthWeight: 0.5,
            DurabilityWeight: 0.5,
            FlexibilityWeight: 0.5,
            MagicalAffinityWeight: 0.5,
            MagicalConductivityWeight: 0.5,
            StabilityWeight: 0.5);

        Assert.That(weights.IsNormalized, Is.False);
    }

    // ── GetQualityGrade ──────────────────────────────────────────

    [TestCase(1.00, "Legendary")]
    [TestCase(0.95, "Legendary")]
    [TestCase(0.90, "Epic")]
    [TestCase(0.85, "Epic")]
    [TestCase(0.80, "Superior")]
    [TestCase(0.75, "Superior")]
    [TestCase(0.65, "Fine")]
    [TestCase(0.60, "Fine")]
    [TestCase(0.50, "Common")]
    [TestCase(0.40, "Common")]
    [TestCase(0.30, "Poor")]
    [TestCase(0.20, "Poor")]
    [TestCase(0.10, "Trash")]
    [TestCase(0.00, "Trash")]
    public void GetQualityGrade_returnsExpectedLabel(double score, string expectedGrade)
    {
        Assert.That(MaterialQualityCalculator.GetQualityGrade(score), Is.EqualTo(expectedGrade));
    }

    // ── GetQualityTier ───────────────────────────────────────────

    [TestCase(1.0, 10)]
    [TestCase(0.95, 9)]
    [TestCase(0.50, 5)]
    [TestCase(0.0, 0)]
    public void GetQualityTier_mapsScoreToTier(double score, int expectedTier)
    {
        Assert.That(MaterialQualityCalculator.GetQualityTier(score), Is.EqualTo(expectedTier));
    }
}
