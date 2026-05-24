using RandomDungeonFighter.GraphicsEngine.Scenes;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes;

[TestFixture]
public sealed class SceneLayoutPolicyTest
{
    [Test]
    public void ComputePadding_clamps_for_typical_1080p_width()
    {
        var padding = SceneLayoutPolicy.ComputePadding(1920f);
        Assert.That(padding, Is.EqualTo(76.8f).Within(0.01f));
    }

    [Test]
    public void ComputePadding_uses_minimum_on_narrow_screens()
    {
        Assert.That(SceneLayoutPolicy.ComputePadding(100f), Is.EqualTo(20f));
    }

    [Test]
    public void ComputeAvailableWidth_subtracts_padding_and_column_gutters()
    {
        const float screenWidth = 800f;
        const float padding = 32f;
        const float columnPad = 8f;
        const int columns = 2;

        var available = SceneLayoutPolicy.ComputeAvailableWidth(screenWidth, padding, columnPad, columns);
        Assert.That(available, Is.EqualTo(704f).Within(0.01f));
    }

    [Test]
    public void ComputeAvailableWidth_never_returns_negative()
    {
        var available = SceneLayoutPolicy.ComputeAvailableWidth(10f, 80f, 12f, 4);
        Assert.That(available, Is.EqualTo(0f));
    }
}
