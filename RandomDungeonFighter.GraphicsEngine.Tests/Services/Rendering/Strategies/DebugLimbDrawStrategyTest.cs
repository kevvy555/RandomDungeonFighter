using System;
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
public sealed class DebugLimbDrawStrategyTest
{
    private GraphicsDevice? _device;
    private SpriteBatch? _spriteBatch;
    private Texture2D? _pixel;
    private Texture2D? _weapon;

    [OneTimeSetUp]
    public void FixtureSetUp()
    {
        var pp = new PresentationParameters
        {
            BackBufferWidth = 64,
            BackBufferHeight = 64,
            BackBufferFormat = SurfaceFormat.Color,
            DepthStencilFormat = DepthFormat.None,
            IsFullScreen = false,
        };
        _device = new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.HiDef, pp);
        _spriteBatch = new SpriteBatch(_device);
        _pixel = new Texture2D(_device, 1, 1, false, SurfaceFormat.Color);
        _pixel.SetData(new[] { Color.White });
        _weapon = new Texture2D(_device, 8, 16, false, SurfaceFormat.Color);
        _weapon.SetData(Enumerable.Repeat(Color.White, 8 * 16).ToArray());
    }

    [OneTimeTearDown]
    public void FixtureTearDown()
    {
        _weapon?.Dispose();
        _pixel?.Dispose();
        _spriteBatch?.Dispose();
        _device?.Dispose();
    }

    private static BodyPartComponent Part(BodyPartType type, int sideIndex, float w = 0.2f, float h = 0.15f) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), type, w, h, 0.1) { SideIndex = sideIndex };

    private static LimbLayoutEntry Entry(BodyPartType type, int sideIndex) =>
        new()
        {
            Part = Part(type, sideIndex),
            RestOffset = Vector2.Zero,
            NormSize = new Vector2(0.2f, 0.2f),
            SideIndex = sideIndex,
            ParentPartType = BodyPartType.Torso,
        };

    [Test]
    public void Constructor_NullPixel_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _ = new DebugLimbDrawStrategy(null!));
    }

    [Test]
    public void DrawLimb_Head_DoesNotThrow()
    {
        var strategy = new DebugLimbDrawStrategy(_pixel!);
        var entry = Entry(BodyPartType.Head, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawLimb(_spriteBatch, entry, new Vector2(32f, 32f), 40f, 30f, 0.1f, 1f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawLimb_Torso_DoesNotThrow()
    {
        var strategy = new DebugLimbDrawStrategy(_pixel!);
        var entry = Entry(BodyPartType.Torso, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawLimb(_spriteBatch, entry, new Vector2(32f, 32f), 48f, 32f, 0f, 0.75f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawLimb_LeftEar_FlipsSprite_DoesNotThrow()
    {
        var strategy = new DebugLimbDrawStrategy(_pixel!);
        var entry = Entry(BodyPartType.Ear, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawLimb(_spriteBatch, entry, new Vector2(20f, 20f), 16f, 20f, 0.2f, 1f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawLimb_ArmChain_DoesNotThrow()
    {
        var strategy = new DebugLimbDrawStrategy(_pixel!);
        var entry = Entry(BodyPartType.UpperArm, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawLimb(_spriteBatch, entry, new Vector2(32f, 32f), 24f, 80f, 0.05f, 1f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawLimb_LegChain_UpperLowerFoot_DoesNotThrow()
    {
        var strategy = new DebugLimbDrawStrategy(_pixel!);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            foreach (var partType in new[]
                     {
                         BodyPartType.UpperLeg, BodyPartType.LowerLeg, BodyPartType.Foot,
                     })
            {
                var entry = Entry(partType, 0);
                strategy.DrawLimb(_spriteBatch, entry, new Vector2(32f, 32f), 24f, 72f, 0f, 1f);
            }
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawOrgan_Brain_DoesNotThrow()
    {
        var strategy = new DebugLimbDrawStrategy(_pixel!);
        var entry = Entry(BodyPartType.Brain, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawOrgan(_spriteBatch, entry, new Vector2(32f, 32f), 20f, 16f, 0f, 0.9f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawEquipment_DoesNotThrow()
    {
        var strategy = new DebugLimbDrawStrategy(_pixel!);
        var entry = Entry(BodyPartType.Hand, 1);
        var worn = new WornItemEntry
        {
            ItemId = new EntityId(Guid.NewGuid()),
            ItemPartId = new EntityId(Guid.NewGuid()),
            LayerIndex = 0,
            MaterialCategory = "Cloth",
        };
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawEquipment(_spriteBatch, entry, new Vector2(32f, 32f), 28f, 22f, 0.1f, worn);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawHeldItem_WithWeaponTexture_DoesNotThrow()
    {
        var strategy = new DebugLimbDrawStrategy(_pixel!);
        var hand = Entry(BodyPartType.Hand, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawHeldItem(_spriteBatch, hand, new Vector2(32f, 32f), 20f, 20f, 0.3f, _weapon, 0.5f, 64f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawHeldItem_NullWeapon_DrawsPlaceholder_DoesNotThrow()
    {
        var strategy = new DebugLimbDrawStrategy(_pixel!);
        var hand = Entry(BodyPartType.Hand, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawHeldItem(_spriteBatch, hand, new Vector2(32f, 32f), 20f, 24f, 0f, null, 1f, 64f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }

    [Test]
    public void DrawLimb_TransparencyClamped_DoesNotThrow()
    {
        var strategy = new DebugLimbDrawStrategy(_pixel!);
        var entry = Entry(BodyPartType.Foot, 0);
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        try
        {
            strategy.DrawLimb(_spriteBatch, entry, new Vector2(32f, 32f), 10f, 10f, 0f, 1.5f);
            strategy.DrawLimb(_spriteBatch, entry, new Vector2(32f, 32f), 10f, 10f, 0f, -0.2f);
        }
        finally
        {
            _spriteBatch.End();
        }
    }
}
