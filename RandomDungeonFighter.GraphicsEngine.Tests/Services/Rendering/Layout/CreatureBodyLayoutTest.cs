using System;
using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Layout;

[TestFixture]
public sealed class CreatureBodyLayoutTest
{
    private static BodyPartComponent Part(BodyPartType type, int side, double w, double h, double d) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, w, h, d) { SideIndex = side };

    [Test]
    public void ComputeLayout_LegSegments_UseHeightForNormSizeY_SameAsArms()
    {
        float torsoW = 100f;
        // Depth differs from Height so we can tell which dimension feeds the renderer.
        var parts = new List<BodyPartComponent>
        {
            Part(BodyPartType.Torso, 0, torsoW, 60, 40),
            Part(BodyPartType.UpperLeg, 0, 20, 50, 15),
            Part(BodyPartType.UpperLeg, 1, 20, 50, 15),
            Part(BodyPartType.LowerLeg, 0, 18, 45, 14),
            Part(BodyPartType.LowerLeg, 1, 18, 45, 14),
            Part(BodyPartType.Foot, 0, 30, 8, 28),
            Part(BodyPartType.Foot, 1, 30, 8, 28),
            Part(BodyPartType.Toe, 0, 8, 12, 6),
            Part(BodyPartType.Toe, 1, 8, 12, 6),
        };

        var layout = new CreatureBodyLayout().ComputeLayout(parts);

        var ul0 = layout.Find(e => e.Part.PartType == BodyPartType.UpperLeg && e.SideIndex == 0);
        var ll0 = layout.Find(e => e.Part.PartType == BodyPartType.LowerLeg && e.SideIndex == 0);
        var ft0 = layout.Find(e => e.Part.PartType == BodyPartType.Foot && e.SideIndex == 0);

        Assert.That(ul0, Is.Not.Null);
        Assert.That(ll0, Is.Not.Null);
        Assert.That(ft0, Is.Not.Null);

        Assert.That(ul0!.NormSize.Y, Is.EqualTo(50f / torsoW).Within(1e-4f),
            "Upper leg visible length must use Height (species slot), not Depth.");
        Assert.That(ll0!.NormSize.Y, Is.EqualTo(45f / torsoW).Within(1e-4f),
            "Lower leg visible length must use Height, not Depth.");
        // Foot remains footprint: NormSize.Y = Depth (heel–toe), not Height.
        Assert.That(ft0!.NormSize.Y, Is.EqualTo(28f / torsoW).Within(1e-4f));

        float hipLineY = 0f; // Torso centre — legs attach through mid-depth, not the +Y torso edge.
        float ulLen = 50f / torsoW;
        float llLen = 45f / torsoW;
        float footD = 28f / torsoW;
        float toeLen = 12f / torsoW;
        float kneeY = hipLineY + ulLen;
        float ankleY = kneeY + llLen;
        float footCentreY = ankleY + footD * 0.5f;
        float toeY = ankleY + footD + toeLen * 0.5f;

        var toe0 = layout.Find(e => e.Part.PartType == BodyPartType.Toe && e.SideIndex == 0);
        Assert.That(toe0, Is.Not.Null);
        Assert.That(ul0.RestOffset.Y, Is.EqualTo(hipLineY + ulLen * 0.5f).Within(1e-3f));
        Assert.That(ll0.RestOffset.Y, Is.EqualTo(kneeY + llLen * 0.5f).Within(1e-3f));
        Assert.That(ft0.RestOffset.Y, Is.EqualTo(footCentreY).Within(1e-3f));
        Assert.That(toe0!.RestOffset.Y, Is.EqualTo(toeY).Within(1e-3f));
        Assert.That(toe0.RestOffset.Y, Is.GreaterThan(ft0.RestOffset.Y));
        Assert.That(ft0.RestOffset.Y, Is.GreaterThan(ll0.RestOffset.Y));
        Assert.That(ll0.RestOffset.Y, Is.GreaterThan(ul0.RestOffset.Y));
    }

    [Test]
    public void ComputeLayout_OrcSpiderBody_DoesNotThrow_OnOrganDeferredLayout()
    {
        var speciesStore = new SpeciesDefinitionStore();
        InitialSpeciesData.SeedAll(speciesStore);
        var speciesDef = speciesStore.GetSpecies("orc_spider");
        var bodyGen = new SpeciesBodyGenerator();
        Func<DefinitionId, double> density = _ => 1000.0;
        var parts = bodyGen.Generate(speciesDef, seed: 4242, density);

        Assert.That(() => _ = new CreatureBodyLayout().ComputeLayout(parts), Throws.Nothing);
    }
}
