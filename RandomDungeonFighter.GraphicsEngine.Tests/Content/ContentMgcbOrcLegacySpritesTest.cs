namespace RandomDungeonFighter.GraphicsEngine.Tests.Content;

/// <summary>
/// <see cref="MonsterRenderer"/> legacy <see cref="CharacterBodyRenderer"/> paths are
/// <c>{SpritePrefix}{HeadAndShoulders|FrontLeftArm|...}</c> with Orc prefix
/// <c>Images/Creatures/Orc/Limbs/Orc</c>. These must appear in Content.mgcb or fresh builds
/// omit the corresponding .xnb and content load fails.
/// </summary>
[TestFixture]
public class ContentMgcbOrcLegacySpritesTest
{
    private static string ResolveContentMgcbPath()
    {
        // .../RandomDungeonFighter.GraphicsEngine.Tests/bin/<cfg>/<tfm>/
        var testBin = TestContext.CurrentContext.TestDirectory;
        var repoRoot = Path.GetFullPath(Path.Combine(testBin, "..", "..", "..", ".."));
        return Path.Combine(repoRoot, "RandomDungeonFighter.GraphicsEngine", "Content", "Content.mgcb");
    }

    [Test]
    public void ContentMgcb_DefinesOrcLegacyCompositeBuilds()
    {
        var path = ResolveContentMgcbPath();
        Assert.That(File.Exists(path), Is.True, $"Expected Content.mgcb at {path}");

        var text = File.ReadAllText(path);

        static void AssertBuildLine(string line, string mgcb, string filePath)
        {
            Assert.That(mgcb, Does.Contain(line),
                $"Content.mgcb must include a build entry for {filePath} (legacy CharacterBodyRenderer / MonsterRenderer).");
        }

        AssertBuildLine("/build:Images/Creatures/Orc/Limbs/DeadOrc.png", text, "DeadOrc");
        AssertBuildLine("/build:Images/Creatures/Orc/Limbs/OrcHeadAndShoulders.png", text, "OrcHeadAndShoulders");
        AssertBuildLine("/build:Images/Creatures/Orc/Limbs/OrcFrontLeftArm.png", text, "OrcFrontLeftArm");
        AssertBuildLine("/build:Images/Creatures/Orc/Limbs/OrcFrontRightArm.png", text, "OrcFrontRightArm");
        AssertBuildLine("/build:Images/Creatures/Orc/Limbs/OrcFrontLeftFoot.png", text, "OrcFrontLeftFoot");
        AssertBuildLine("/build:Images/Creatures/Orc/Limbs/OrcFrontRightFoot.png", text, "OrcFrontRightFoot");
        AssertBuildLine("/build:Images/Creatures/Orc/Limbs/OrcRearLeftFoot.png", text, "OrcRearLeftFoot");
        AssertBuildLine("/build:Images/Creatures/Orc/Limbs/OrcRearRightFoot.png", text, "OrcRearRightFoot");
        AssertBuildLine("/build:Images/Creatures/Orc/Limbs/OrcTorso.png", text, "OrcTorso");
    }

    [Test]
    public void ContentMgcb_DefinesOrcSpiderLegacyCompositeBuilds()
    {
        var path = ResolveContentMgcbPath();
        Assert.That(File.Exists(path), Is.True, $"Expected Content.mgcb at {path}");

        var text = File.ReadAllText(path);

        Assert.That(text, Does.Contain("/build:Images/Creatures/Orc_Spider/Limbs/DeadOrc.png"));
        Assert.That(text, Does.Contain("/build:Images/Creatures/Orc_Spider/Limbs/OrcHeadAndShoulders.png"));
        Assert.That(text, Does.Contain("/build:Images/Creatures/Orc_Spider/Limbs/OrcFrontLeftArm.png"));
        Assert.That(text, Does.Contain("/build:Images/Creatures/Orc_Spider/Limbs/OrcFrontRightArm.png"));
        Assert.That(text, Does.Contain("/build:Images/Creatures/Orc_Spider/Limbs/OrcFrontLeftFoot.png"));
        Assert.That(text, Does.Contain("/build:Images/Creatures/Orc_Spider/Limbs/OrcFrontRightFoot.png"));
        Assert.That(text, Does.Contain("/build:Images/Creatures/Orc_Spider/Limbs/OrcRearLeftFoot.png"));
        Assert.That(text, Does.Contain("/build:Images/Creatures/Orc_Spider/Limbs/OrcRearRightFoot.png"));
        Assert.That(text, Does.Contain("/build:Images/Creatures/Orc_Spider/Limbs/OrcTorso.png"));
    }

    [Test]
    public void ContentMgcb_OrcSpiderOrcTorso_IsNotDuplicated()
    {
        var path = ResolveContentMgcbPath();
        var text = File.ReadAllText(path);
        var needle = "/build:Images/Creatures/Orc_Spider/Limbs/OrcTorso.png";
        var count = 0;
        var idx = 0;
        while ((idx = text.IndexOf(needle, idx, StringComparison.Ordinal)) >= 0)
        {
            count++;
            idx += needle.Length;
        }

        Assert.That(count, Is.EqualTo(1), "Duplicate Orc_Spider OrcTorso build entries break MGCB tooling expectations.");
    }
}
