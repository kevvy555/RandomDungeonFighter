using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;
using RandomDungeonFighter.GraphicsEngine.Rendering.Strategies;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering.Strategies;

[TestFixture]
public sealed class TextureLimbDrawStrategyTest
{
    private GraphicsDevice? _device;
    private SpriteBatch? _spriteBatch;
    private Texture2D? _pixel;
    private Texture2D? _limbTex;
    private Texture2D? _headTex;
    private Texture2D? _weapon;

    [OneTimeSetUp]
    public void FixtureSetUp()
    {
        var pp = new PresentationParameters
        {
            BackBufferWidth = 128,
            BackBufferHeight = 128,
            BackBufferFormat = SurfaceFormat.Color,
            DepthStencilFormat = DepthFormat.None,
            IsFullScreen = false,
        };
        _device = new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.HiDef, pp);
        _spriteBatch = new SpriteBatch(_device);
        _pixel = SolidTexture(_device, 1, 1);
        _limbTex = SolidTexture(_device, 32, 24);
        _headTex = SolidTexture(_device, 64, 48);
        _weapon = SolidTexture(_device, 4, 12);
    }

    [OneTimeTearDown]
    public void FixtureTearDown()
    {
        _weapon?.Dispose();
        _headTex?.Dispose();
        _limbTex?.Dispose();
        _pixel?.Dispose();
        _spriteBatch?.Dispose();
        _device?.Dispose();
    }

    private static Texture2D SolidTexture(GraphicsDevice device, int w, int h)
    {
        var t = new Texture2D(device, w, h, false, SurfaceFormat.Color);
        t.SetData(Enumerable.Repeat(Color.White, w * h).ToArray());
        return t;
    }

    private static BodyPartComponent Part(BodyPartType type, int sideIndex) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, 0.2, 0.2, 0.1) { SideIndex = sideIndex };

    private static LimbLayoutEntry Entry(BodyPartType type, int sideIndex) =>
        new()
        {
            Part = Part(type, sideIndex),
            RestOffset = Vector2.Zero,
            NormSize = new Vector2(0.2f, 0.2f),
            SideIndex = sideIndex,
            ParentPartType = BodyPartType.Torso,
        };

    private TextureLimbDrawStrategy CreateStrategy() =>
        new(new DebugLimbDrawStrategy(_pixel!));

    [Test]
    public void CurvedCropCurvature_MatchesExpected()
    {
        Assert.That(TextureLimbDrawStrategy.CurvedCropCurvature, Is.EqualTo(0.15f).Within(1e-6f));
    }

    [Test]
    public void Constructor_NullFallback_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _ = new TextureLimbDrawStrategy(null!));
    }

    [Test]
    public void LoadSpeciesTextures_EmptySpeciesId_DoesNotInvokeLoader()
    {
        var paths = new List<string>();
        var strategy = CreateStrategy();
        strategy.LoadSpeciesTextures("", path =>
        {
            paths.Add(path);
            return null;
        });
        strategy.LoadSpeciesTextures(null!, path =>
        {
            paths.Add(path);
            return null;
        });

        Assert.That(paths, Is.Empty);
    }

    [Test]
    public void LoadSpeciesTextures_RequestsLimbBackAndHeadFacePaths()
    {
        var paths = new List<string>();
        var strategy = CreateStrategy();
        strategy.LoadSpeciesTextures("Orc", path =>
        {
            paths.Add(path);
            return null;
        });

        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Limbs/Head"));
        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Limbs/Head_Back"));
        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Limbs/Head_Front"));
        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Limbs/Head_Left"));
        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Limbs/Head_Right"));
        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Limbs/Torso"));
        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Organs/Brain"));
    }

    [Test]
    public void LoadSpeciesTextures_FirstInvocation_LoadsEachConventionPathOnce()
    {
        var paths = new List<string>();
        var strategy = CreateStrategy();
        strategy.LoadSpeciesTextures("X", path =>
        {
            paths.Add(path);
            return null;
        });

        // 18 external parts x (limb + back), plus 6 head face paths, plus 6 organ paths.
        const int expectedFirstLoadCalls = 18 * 2 + 6 + 6;
        Assert.That(paths.Count, Is.EqualTo(expectedFirstLoadCalls));
    }

    [Test]
    public void LoadSpeciesTextures_SecondCallSameSpecies_DoesNotCallLoaderAgain()
    {
        var paths = new List<string>();
        Texture2D? loader(string p)
        {
            paths.Add(p);
            return null;
        }

        var strategy = CreateStrategy();
        strategy.LoadSpeciesTextures("Goblin", loader);
        int afterFirst = paths.Count;
        strategy.LoadSpeciesTextures("Goblin", loader);

        Assert.That(afterFirst, Is.GreaterThan(0));
        Assert.That(paths.Count, Is.EqualTo(afterFirst));
    }

    [Test]
    public void DrawLimb_MissingTexture_DelegatesToFallback_DoesNotThrow()
    {
        var strategy = CreateStrategy();
        strategy.SetSpecies("None");
        var entry = Entry(BodyPartType.Hand, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawLimb(_spriteBatch, entry, new Vector2(40f, 40f), 24f, 20f, 0f, 1f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawLimb_WithTorsoTexture_CrossfadeAngles_DoesNotThrow()
    {
        var strategy = CreateStrategy();
        strategy.LoadSpeciesTextures("TestA", path =>
            path.Contains("Limbs/Torso", StringComparison.Ordinal) && !path.Contains("_Back", StringComparison.Ordinal)
                ? _limbTex
                : path.Contains("Limbs/Torso_Back", StringComparison.Ordinal) ? _limbTex : null);
        strategy.SetSpecies("TestA");
        var entry = Entry(BodyPartType.Torso, 0);
        float pitchBeyondFade = 1.2f;
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawLimb(_spriteBatch, entry, new Vector2(48f, 48f), 80f, 60f, 0.05f, 1f,
                animPitch: pitchBeyondFade, animYaw: 0f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawLimb_WithHeadTexture_BoxProjection_DoesNotThrow()
    {
        var strategy = CreateStrategy();
        strategy.LoadSpeciesTextures("TestB", path =>
            path.Contains("Limbs/Head", StringComparison.Ordinal) && !path.Contains("_Back", StringComparison.Ordinal)
            && !path.Contains("_Front", StringComparison.Ordinal)
            && !path.Contains("_Left", StringComparison.Ordinal)
            && !path.Contains("_Right", StringComparison.Ordinal)
                ? _headTex
                : null);
        strategy.SetSpecies("TestB");
        var entry = Entry(BodyPartType.Head, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawLimb(_spriteBatch, entry, new Vector2(64f, 64f), 100f, 80f, 0.08f, 1f,
                animPitch: MathHelper.PiOver4, animRoll: MathHelper.PiOver4);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawOrgan_WithTexture_DoesNotThrow()
    {
        var strategy = CreateStrategy();
        strategy.LoadSpeciesTextures("TestC", path =>
            path.Contains("Organs/Heart", StringComparison.Ordinal) ? _limbTex : null);
        strategy.SetSpecies("TestC");
        var entry = Entry(BodyPartType.Heart, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawOrgan(_spriteBatch, entry, new Vector2(40f, 40f), 30f, 24f, 0f, 0.85f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawOrgan_MissingTexture_Fallback_DoesNotThrow()
    {
        var strategy = CreateStrategy();
        strategy.SetSpecies("TestD");
        var entry = Entry(BodyPartType.Lung, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawOrgan(_spriteBatch, entry, new Vector2(40f, 40f), 28f, 22f, 0f, 1f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawEquipment_AlwaysUsesFallback_DoesNotThrow()
    {
        var strategy = CreateStrategy();
        strategy.LoadSpeciesTextures("TestE", _ => _limbTex);
        strategy.SetSpecies("TestE");
        var entry = Entry(BodyPartType.Hand, 0);
        var worn = new WornItemEntry
        {
            ItemId = new EntityId(Guid.NewGuid()),
            ItemPartId = new EntityId(Guid.NewGuid()),
            LayerIndex = 0,
            MaterialCategory = "Leather",
        };
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawEquipment(_spriteBatch, entry, new Vector2(50f, 50f), 32f, 28f, 0f, worn);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawHeldItem_NullWeapon_DoesNotThrow()
    {
        var strategy = CreateStrategy();
        var hand = Entry(BodyPartType.Hand, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawHeldItem(_spriteBatch, hand, new Vector2(60f, 60f), 20f, 20f, 0f, null, 1f, 80f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawHeldItem_WithWeapon_DoesNotThrow()
    {
        var strategy = CreateStrategy();
        var hand = Entry(BodyPartType.Hand, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawHeldItem(_spriteBatch, hand, new Vector2(60f, 60f), 20f, 20f, 0.2f, _weapon, 0.5f, 80f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void SetSpecies_Null_ClearsSpeciesContext_SoDrawUsesFallback()
    {
        var strategy = CreateStrategy();
        strategy.LoadSpeciesTextures("TestF", _ => _limbTex);
        strategy.SetSpecies("TestF");
        strategy.SetSpecies(null!);
        var entry = Entry(BodyPartType.Foot, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawLimb(_spriteBatch, entry, new Vector2(32f, 32f), 20f, 18f, 0f, 1f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }
}
