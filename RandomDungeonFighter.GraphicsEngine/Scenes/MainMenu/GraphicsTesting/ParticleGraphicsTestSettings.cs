using System;
using Microsoft.Xna.Framework;
using Nez;
using Nez.Particles;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.GraphicsTesting;

/// <summary>Editable state for the particle tester UI and serialization.</summary>
public sealed class ParticleGraphicsTestSettings
{
    public ParticleEmitterType EmitterType = ParticleEmitterType.Gravity;

    /// <summary>When true, <see cref="DurationSeconds"/> is ignored and duration is -1.</summary>
    public bool InfiniteDuration = true;

    public float DurationSeconds = 1f;

    public uint MaxParticles = 80;

    public float EmissionRate = 25f;

    public bool SimulateInWorldSpace = true;

    public float SourcePositionVarianceX = 6f;

    public float SourcePositionVarianceY = 6f;

    public float Speed = 40f;

    public float SpeedVariance = 12f;

    public float ParticleLifespan = 0.8f;

    public float ParticleLifespanVariance = 0.15f;

    /// <summary>Primary emission direction in degrees (Nez stores degrees then converts internally).</summary>
    public float AngleDegrees = 90f;

    public float AngleVarianceDegrees = 20f;

    public float GravityX;

    public float GravityY = 15f;

    public float RadialAcceleration;

    public float RadialAccelVariance;

    public float TangentialAcceleration;

    public float TangentialAccelVariance;

    public Color StartColor = new(200, 40, 40, 200);

    public Color FinishColor = new(200, 40, 40, 0);

    public Color StartColorVariance = new(25, 15, 15, 35);

    public Color FinishColorVariance = new(12, 8, 8, 15);

    /// <summary>Unscaled particle diameter fields (scaled by <see cref="EmitterVisualScale"/> on apply).</summary>
    public float BaseStartParticleSize = 2.5f;

    public float BaseStartParticleSizeVariance = 1f;

    public float BaseFinishParticleSize = 4f;

    public float BaseFinishParticleSizeVariance = 1.2f;

    public float RotationStartDegrees;

    public float RotationStartVarianceDegrees;

    public float RotationEndDegrees = 360f;

    public float RotationEndVarianceDegrees;

    public float RadialMaxRadius = 100f;

    public float RadialMaxRadiusVariance;

    public float RadialMinRadius = 10f;

    public float RadialMinRadiusVariance;

    public float RotatePerSecondDegrees = 180f;

    public float RotatePerSecondVarianceDegrees;

    public int StartPresetIndex;

    public int FinishPresetIndex;

    public bool SameFinishAsStart;

    /// <summary>Uniform multiplier for particle sizes (not spawn variance).</summary>
    public float EmitterVisualScale = 1f;

    public float LocalOffsetX;

    public float LocalOffsetY;

    public int BlendPresetIndex;

    public ParticleGraphicsTestSpriteMode SpriteMode = ParticleGraphicsTestSpriteMode.Pixel;

    public bool CollisionEnabled;

    public float CollisionRadiusScale = 0.8f;

    public float CollisionElasticity = 0.55f;

    public float CollisionFriction = 0.45f;

    public float CollisionLifetimeLoss;

    public float CollisionMinKillSpeedSquared = 25f;

    public float CollisionGravityX;

    public float CollisionGravityY = 180f;

    /// <summary>Bitmask for physics layers (default all).</summary>
    public int CollisionLayersMask = Physics.AllLayers;

    /// <summary>Apply preset RGB from indices while keeping current alpha channels.</summary>
    public void ApplyPresetPickRgbOnly()
    {
        if (SameFinishAsStart)
            FinishPresetIndex = StartPresetIndex;

        ApplyRgbPreserveAlpha(ref StartColor, ParticleGraphicsTestPresetColors.Get(StartPresetIndex));
        ApplyRgbPreserveAlpha(ref FinishColor, ParticleGraphicsTestPresetColors.Get(FinishPresetIndex));
    }

    static void ApplyRgbPreserveAlpha(ref Color target, Color presetRgb)
    {
        target = new Color(presetRgb.R, presetRgb.G, presetRgb.B, target.A);
    }

    /// <summary>Copy tunables into Nez config with particle-size scaling.</summary>
    public void ApplyToConfig(ParticleEmitterConfig cfg, float emitterVisualScaleMultiplier)
    {
        var vs = Math.Clamp(emitterVisualScaleMultiplier, 0.05f, 8f);

        cfg.EmitterType = EmitterType;
        cfg.Duration = InfiniteDuration ? -1f : Math.Max(0.001f, DurationSeconds);
        cfg.MaxParticles = MaxParticles;
        cfg.EmissionRate = Math.Max(0f, EmissionRate);
        cfg.SimulateInWorldSpace = SimulateInWorldSpace;
        cfg.SourcePositionVariance = new Vector2(SourcePositionVarianceX, SourcePositionVarianceY);
        cfg.Speed = Speed;
        cfg.SpeedVariance = SpeedVariance;
        cfg.ParticleLifespan = Math.Max(0.01f, ParticleLifespan);
        cfg.ParticleLifespanVariance = Math.Max(0f, ParticleLifespanVariance);
        cfg.Angle = AngleDegrees;
        cfg.AngleVariance = AngleVarianceDegrees;
        cfg.Gravity = new Vector2(GravityX, GravityY);
        cfg.RadialAcceleration = RadialAcceleration;
        cfg.RadialAccelVariance = RadialAccelVariance;
        cfg.TangentialAcceleration = TangentialAcceleration;
        cfg.TangentialAccelVariance = TangentialAccelVariance;
        cfg.StartColor = StartColor;
        cfg.FinishColor = FinishColor;
        cfg.StartColorVariance = StartColorVariance;
        cfg.FinishColorVariance = FinishColorVariance;

        cfg.StartParticleSize = BaseStartParticleSize * vs;
        cfg.StartParticleSizeVariance = BaseStartParticleSizeVariance * vs;
        cfg.FinishParticleSize = BaseFinishParticleSize * vs;
        cfg.FinishParticleSizeVariance = BaseFinishParticleSizeVariance * vs;

        cfg.RotationStart = RotationStartDegrees;
        cfg.RotationStartVariance = RotationStartVarianceDegrees;
        cfg.RotationEnd = RotationEndDegrees;
        cfg.RotationEndVariance = RotationEndVarianceDegrees;

        cfg.MaxRadius = RadialMaxRadius;
        cfg.MaxRadiusVariance = RadialMaxRadiusVariance;
        cfg.MinRadius = RadialMinRadius;
        cfg.MinRadiusVariance = RadialMinRadiusVariance;
        cfg.RotatePerSecond = RotatePerSecondDegrees;
        cfg.RotatePerSecondVariance = RotatePerSecondVarianceDegrees;

        ParticleGraphicsTestBlendPresets.Apply(BlendPresetIndex, out var bs, out var bd);
        cfg.BlendFuncSource = bs;
        cfg.BlendFuncDestination = bd;
    }

    /// <summary>Apply collision settings (does not toggle Enabled).</summary>
    public void ApplyToCollision(ref ParticleCollisionConfig collision)
    {
        collision.RadiusScale = Math.Clamp(CollisionRadiusScale, 0.05f, 4f);
        collision.Elasticity = Math.Clamp(CollisionElasticity, 0f, 1f);
        collision.Friction = Math.Clamp(CollisionFriction, 0f, 1f);
        collision.LifetimeLoss = Math.Clamp(CollisionLifetimeLoss, 0f, 1f);
        collision.MinKillSpeedSquared = CollisionMinKillSpeedSquared;
        collision.Gravity = new Vector2(CollisionGravityX, CollisionGravityY);
        collision.CollidesWithLayers = CollisionLayersMask;
    }

    /// <summary>Multiply base particle sizes without touching spawn variance radii.</summary>
    public static void ApplyVisualScaleToParticleSizes(
        float baseStart, float baseStartVar, float baseFinish, float baseFinishVar,
        float scale,
        out float start, out float startVar, out float finish, out float finishVar)
    {
        var vs = Math.Clamp(scale, 0.05f, 8f);
        start = baseStart * vs;
        startVar = baseStartVar * vs;
        finish = baseFinish * vs;
        finishVar = baseFinishVar * vs;
    }
}
