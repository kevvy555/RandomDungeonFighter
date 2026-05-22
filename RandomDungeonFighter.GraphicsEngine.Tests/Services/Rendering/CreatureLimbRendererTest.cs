using System.Collections.Generic;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.GraphicsEngine.Rendering;
using RandomDungeonFighter.GraphicsEngine.Rendering.Layout;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class CreatureLimbRendererTest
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
            BackBufferWidth = 128,
            BackBufferHeight = 128,
            BackBufferFormat = SurfaceFormat.Color,
            DepthStencilFormat = DepthFormat.None,
            IsFullScreen = false,
        };
        _device = new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.HiDef, pp);
        _spriteBatch = new SpriteBatch(_device);
        _pixel = new Texture2D(_device, 1, 1, false, SurfaceFormat.Color);
        _pixel.SetData(new[] { Color.White });
        _weapon = new Texture2D(_device, 4, 8, false, SurfaceFormat.Color);
        _weapon.SetData(new Color[4 * 8]);
    }

    [OneTimeTearDown]
    public void FixtureTearDown()
    {
        _weapon?.Dispose();
        _pixel?.Dispose();
        _spriteBatch?.Dispose();
        _device?.Dispose();
    }

    private static BodyPartComponent Torso() =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), BodyPartType.Torso, 1.0, 0.5, 0.4) { SideIndex = 0 };

    private static BodyPartComponent Head() =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), BodyPartType.Head, 0.4, 0.4, 0.35) { SideIndex = 0 };

    private static BodyPartComponent UpperArm(int sideIndex) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), BodyPartType.UpperArm, 0.15, 0.35, 0.12) { SideIndex = sideIndex };

    private static BodyPartComponent LowerArm(int sideIndex) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), BodyPartType.LowerArm, 0.12, 0.3, 0.1) { SideIndex = sideIndex };

    private static BodyPartComponent Hand(int sideIndex) =>
        new(new EntityId(Guid.NewGuid()), new DefinitionId("test"), BodyPartType.Hand, 0.1, 0.12, 0.08) { SideIndex = sideIndex };

    private static List<LimbLayoutEntry>? GetCachedLayout(CreatureLimbRenderer renderer)
    {
        var field = typeof(CreatureLimbRenderer).GetField("_cachedLayout", BindingFlags.Instance | BindingFlags.NonPublic);
        return field?.GetValue(renderer) as List<LimbLayoutEntry>;
    }

    private void BeginDraw()
    {
        _spriteBatch!.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
    }

    private void EndDraw()
    {
        _spriteBatch!.End();
    }

    [Test]
    public void Constructor_NullPixel_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => _ = new CreatureLimbRenderer(null!));
    }

    [Test]
    public void DrawWithPose_WithHandHoldTilt_CapturesPerHandWeaponPoseSnapshot()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent>
        {
            Torso(),
            UpperArm(0),
            LowerArm(0),
            Hand(0),
        };
        var holdTilt = MathF.PI / 3f;

        BeginDraw();
        try
        {
            renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "S",
                new AnimationPose(),
                isDebugMode: true,
                weaponTexture: _weapon,
                weaponScale: 0.5f,
                heldItemHandSideIndexes: new[] { 0 },
                weaponHoldTiltsBySideIndex: new Dictionary<int, float> { [0] = holdTilt });
        }
        finally
        {
            EndDraw();
        }

        Assert.That(renderer.TryGetLastWeaponHandPoseSnapshot(0, out var snapshot), Is.True);
        Assert.That(snapshot.HoldTiltRadians, Is.EqualTo(holdTilt).Within(1e-6f));
        Assert.That(snapshot.WidthForeshorteningScale, Is.EqualTo(0.5f).Within(1e-5f));
        var expectedLengthScale = MathF.Max(MathF.Cos(MathF.Abs(WeaponGripDefaults.DefaultHandPalmPitchRadians)), 0f);
        Assert.That(snapshot.LengthForeshorteningScale, Is.EqualTo(expectedLengthScale).Within(1e-5f));
        Assert.That(renderer.LastWeaponWidthForeshorteningScale, Is.EqualTo(0.5f).Within(1e-5f));
        Assert.That(renderer.LastWeaponForeshorteningScale, Is.EqualTo(expectedLengthScale).Within(1e-5f));
    }

    [Test]
    public void DrawWithPose_WithCoreSeededGripState_AppliesDefaultTiltYawAndPalmPitch()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent>
        {
            Torso(),
            UpperArm(0),
            LowerArm(0),
            Hand(0),
        };

        BeginDraw();
        try
        {
            renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "S",
                new AnimationPose(),
                isDebugMode: true,
                weaponTexture: _weapon,
                weaponScale: 0.5f,
                heldItemHandSideIndexes: new[] { 0 },
                weaponHoldTiltsBySideIndex: new Dictionary<int, float>
                {
                    [0] = WeaponGripDefaults.DefaultGripTiltRadians,
                },
                weaponHandGripRotationsBySideIndex: new Dictionary<int, float>
                {
                    [0] = WeaponGripDefaults.DefaultWeaponGripYawRadians,
                },
                weaponHandGripPitchesBySideIndex: new Dictionary<int, float>
                {
                    [0] = WeaponGripDefaults.DefaultHandPalmPitchRadians,
                });
        }
        finally
        {
            EndDraw();
        }

        Assert.That(renderer.TryGetLastWeaponHandPoseSnapshot(0, out var snapshot), Is.True);
        Assert.That(snapshot.HoldTiltRadians, Is.EqualTo(WeaponGripDefaults.DefaultGripTiltRadians).Within(1e-6f));
        Assert.That(snapshot.WidthForeshorteningScale,
            Is.EqualTo(MathF.Cos(WeaponGripDefaults.DefaultGripTiltRadians)).Within(1e-5f));
        Assert.That(snapshot.CompositeRotationOffset,
            Is.EqualTo(WeaponGripDefaults.DefaultWeaponGripYawRadians).Within(1e-6f));
        var expectedLengthScale = MathF.Max(
            MathF.Cos(MathF.Abs(WeaponGripDefaults.DefaultHandPalmPitchRadians)),
            0f);
        Assert.That(snapshot.LengthForeshorteningScale, Is.EqualTo(expectedLengthScale).Within(1e-5f),
            "Length scale uses clip pitch with default palm pitch subtracted from anim pitch.");
    }

    [Test]
    public void DrawWithPose_ZeroGripYaw_FacingLeft_CompositeRotationMatchesFacing()
    {
        const float facingLeft = -MathF.PI / 2f;
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent>
        {
            Torso(),
            UpperArm(0),
            LowerArm(0),
            Hand(0),
        };

        BeginDraw();
        try
        {
            renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                facingLeft,
                parts,
                "S",
                new AnimationPose(),
                isDebugMode: true,
                weaponTexture: _weapon,
                weaponScale: 0.5f,
                heldItemHandSideIndexes: new[] { 0 },
                weaponHandGripRotationsBySideIndex: new Dictionary<int, float> { [0] = 0f },
                weaponHandGripPitchesBySideIndex: new Dictionary<int, float>
                {
                    [0] = WeaponGripDefaults.DefaultHandPalmPitchRadians,
                });
        }
        finally
        {
            EndDraw();
        }

        Assert.That(renderer.TryGetLastWeaponHandPoseSnapshot(0, out var snapshot), Is.True);
        Assert.That(snapshot.CompositeRotationOffset, Is.EqualTo(0f).Within(1e-6f));
        Assert.That(facingLeft + snapshot.CompositeRotationOffset, Is.EqualTo(facingLeft).Within(1e-6f));
    }

    [Test]
    public void DrawWithPose_ZeroGripYaw_FacingUp_CompositeRotationOffsetIsZero()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent>
        {
            Torso(),
            UpperArm(0),
            LowerArm(0),
            Hand(0),
        };

        BeginDraw();
        try
        {
            renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "S",
                new AnimationPose(),
                isDebugMode: true,
                weaponTexture: _weapon,
                weaponScale: 0.5f,
                heldItemHandSideIndexes: new[] { 0 },
                weaponHandGripRotationsBySideIndex: new Dictionary<int, float> { [0] = 0f });
        }
        finally
        {
            EndDraw();
        }

        Assert.That(renderer.TryGetLastWeaponHandPoseSnapshot(0, out var snapshot), Is.True);
        Assert.That(snapshot.CompositeRotationOffset, Is.EqualTo(0f).Within(1e-6f));
    }

    [Test]
    public void Draw_NullParts_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        BeginDraw();
        try
        {
            Assert.DoesNotThrow(() => renderer.Draw(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                null!,
                "TestSpecies",
                isDebugMode: true));
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void Draw_EmptyParts_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        BeginDraw();
        try
        {
            Assert.DoesNotThrow(() => renderer.Draw(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                Array.Empty<BodyPartComponent>(),
                "TestSpecies",
                isDebugMode: true));
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void Draw_PartsWithoutTorso_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent> { Head() };
        BeginDraw();
        try
        {
            Assert.DoesNotThrow(() => renderer.Draw(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "TestSpecies",
                isDebugMode: true));
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void Draw_MinimalTorso_DebugMode_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent> { Torso() };
        BeginDraw();
        try
        {
            Assert.DoesNotThrow(() => renderer.Draw(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0.25f,
                parts,
                "TestSpecies",
                isDebugMode: true));
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void Draw_TextureMode_MissingTexturesFallsBack_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        renderer.LoadSpeciesTextures("TestSpecies", _ => null);
        var parts = new List<BodyPartComponent> { Torso(), Head() };
        BeginDraw();
        try
        {
            Assert.DoesNotThrow(() => renderer.Draw(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "TestSpecies",
                isDebugMode: false));
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void Draw_AutoInitializesAnimation_WhenInitializeAnimationNotCalled_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent> { Torso() };
        BeginDraw();
        try
        {
            renderer.Draw(_spriteBatch!, new Vector2(64f, 64f), 100f, 0f, parts, "S", isDebugMode: true);
        }
        finally
        {
            EndDraw();
        }

        Assert.DoesNotThrow(() =>
        {
            renderer.Update(0.016f, isMoving: false);
            renderer.PlaySwing();
            renderer.StopSwing();
            renderer.PlayDungeonHeadNod();
        });
    }

    [Test]
    public void InitializeAnimation_UpdateGrip_PlaySwing_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent> { Torso(), UpperArm(0), LowerArm(0), Hand(0) };
        var grip = new GripAssessment
        {
            Style = GripStyle.OneHandMedium,
            ParticipatingHandSideIndexes = new[] { 0 },
        };
        renderer.InitializeAnimation(parts, grip);
        renderer.UpdateGrip(grip);
        Assert.DoesNotThrow(() =>
        {
            renderer.Update(0.02f, isMoving: true);
            renderer.PlaySwing();
        });
    }

    [Test]
    public void DrawWithPose_JointConstraints_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        renderer.JointConstraints = JointConstraint.HumanoidDefaults;
        var parts = new List<BodyPartComponent> { Torso(), UpperArm(0), LowerArm(0), Hand(0) };
        var pose = new AnimationPose();
        pose.SetPartPose(BodyPartType.UpperArm, 0, 0.2f, pitch: 0.15f);
        BeginDraw();
        try
        {
            Assert.DoesNotThrow(() => renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0.1f,
                parts,
                "S",
                pose,
                isDebugMode: true,
                hiddenTypes: null));
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void DrawWithPose_HiddenTypes_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent> { Torso(), Head() };
        var hidden = new HashSet<BodyPartType> { BodyPartType.Head };
        BeginDraw();
        try
        {
            Assert.DoesNotThrow(() => renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "S",
                new AnimationPose(),
                isDebugMode: true,
                hidden));
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void DrawWithPose_WornEquipmentOnTorso_DoesNotThrow()
    {
        var torso = Torso();
        torso.WornItems.Add(new WornItemEntry
        {
            ItemId = new EntityId(Guid.NewGuid()),
            ItemPartId = new EntityId(Guid.NewGuid()),
            LayerIndex = 0,
            MaterialCategory = "Cloth",
        });
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent> { torso };
        BeginDraw();
        try
        {
            Assert.DoesNotThrow(() => renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "S",
                new AnimationPose(),
                isDebugMode: true));
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void Draw_LimbInspectorStateMerged_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var inspector = new LimbInspectorRuntimeState();
        var parts = new List<BodyPartComponent> { Torso() };
        inspector.StepRotation(BodyPartType.Torso, parts, sign: 1);
        renderer.LimbInspectorState = inspector;
        BeginDraw();
        try
        {
            Assert.DoesNotThrow(() => renderer.Draw(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "S",
                isDebugMode: true));
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void Draw_TwoHandsWithOneHandedGrip_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent>
        {
            Torso(),
            UpperArm(0), LowerArm(0), Hand(0),
            UpperArm(1), LowerArm(1), Hand(1),
        };
        var grip = new GripAssessment
        {
            Style = GripStyle.OneHandMedium,
            ParticipatingHandSideIndexes = new[] { 0 },
        };
        renderer.InitializeAnimation(parts, grip);
        renderer.SetHeldItemTexture(_weapon, 1f);
        BeginDraw();
        try
        {
            Assert.DoesNotThrow(() => renderer.Draw(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "S",
                isDebugMode: true));
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void DrawWithPose_ExplicitHeldItemHandSideIndexes_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent>
        {
            Torso(),
            UpperArm(0), LowerArm(0), Hand(0),
            UpperArm(1), LowerArm(1), Hand(1),
        };
        BeginDraw();
        try
        {
            Assert.DoesNotThrow(() => renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "S",
                new AnimationPose(),
                isDebugMode: true,
                hiddenTypes: null,
                weaponTexture: _weapon,
                weaponScale: 0.5f,
                heldItemHandSideIndexes: new[] { 1 }));
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void SetHeldItemTexture_NullClears_DrawWithPose_DoesNotThrow()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        renderer.SetHeldItemTexture(_weapon, 1.2f);
        renderer.SetHeldItemTexture(null);
        var parts = new List<BodyPartComponent>
        {
            Torso(),
            UpperArm(0),
            LowerArm(0),
            Hand(0),
        };
        BeginDraw();
        try
        {
            renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "S",
                new AnimationPose(),
                isDebugMode: true,
                weaponTexture: _weapon,
                weaponScale: 0.5f);
        }
        finally
        {
            EndDraw();
        }
    }

    [Test]
    public void InvalidateLayout_And_ClearLayoutCache_ClearInternalCachedLayout()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        var parts = new List<BodyPartComponent> { Torso() };
        BeginDraw();
        try
        {
            renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "S",
                new AnimationPose(),
                isDebugMode: false);
        }
        finally
        {
            EndDraw();
        }

        Assert.That(GetCachedLayout(renderer), Is.Not.Null);

        renderer.InvalidateLayout();
        Assert.That(GetCachedLayout(renderer), Is.Null);

        BeginDraw();
        try
        {
            renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                parts,
                "S",
                new AnimationPose(),
                isDebugMode: false);
        }
        finally
        {
            EndDraw();
        }

        Assert.That(GetCachedLayout(renderer), Is.Not.Null);
        renderer.ClearLayoutCache();
        Assert.That(GetCachedLayout(renderer), Is.Null);
    }

    [Test]
    public void TextureMode_ReusesCachedLayout_UntilInvalidated_ThenIncludesNewParts()
    {
        var renderer = new CreatureLimbRenderer(_pixel!);
        renderer.LoadSpeciesTextures("S", _ => null);

        var torsoOnly = new List<BodyPartComponent> { Torso() };
        BeginDraw();
        try
        {
            renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                torsoOnly,
                "S",
                new AnimationPose(),
                isDebugMode: false);
        }
        finally
        {
            EndDraw();
        }

        var afterTorsoOnly = GetCachedLayout(renderer);
        Assert.That(afterTorsoOnly, Is.Not.Null);
        int countTorsoOnly = afterTorsoOnly!.Count;

        var torsoAndHead = new List<BodyPartComponent> { Torso(), Head() };
        BeginDraw();
        try
        {
            renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                torsoAndHead,
                "S",
                new AnimationPose(),
                isDebugMode: false);
        }
        finally
        {
            EndDraw();
        }

        Assert.That(GetCachedLayout(renderer)!.Count, Is.EqualTo(countTorsoOnly));

        renderer.InvalidateLayout();
        BeginDraw();
        try
        {
            renderer.DrawWithPose(
                _spriteBatch!,
                new Vector2(64f, 64f),
                100f,
                0f,
                torsoAndHead,
                "S",
                new AnimationPose(),
                isDebugMode: false);
        }
        finally
        {
            EndDraw();
        }

        Assert.That(GetCachedLayout(renderer)!.Count, Is.GreaterThan(countTorsoOnly));
    }
}
