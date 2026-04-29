using System;
using Microsoft.Xna.Framework;
using Nez.Particles;

namespace RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.GraphicsTesting;

/// <summary>In-game presets aligned with blood factories for exploration.</summary>
public static class ParticleGraphicsTestRecipes
{
    public const int Count = 3;

    public static readonly string[] Names =
    {
        "Blood drip",
        "Hit burst",
        "Radial ring"
    };

    /// <summary>Apply recipe values onto settings (including blend preset and emitter type).</summary>
    public static void Apply(int recipeIndex, ParticleGraphicsTestSettings s)
    {
        switch (recipeIndex)
        {
            case 0:
                ApplyBloodDrip(s);
                break;
            case 1:
                ApplyHitBurst(s);
                break;
            case 2:
                ApplyRadialRing(s);
                break;
            default:
                ApplyBloodDrip(s);
                break;
        }
    }

    /// <summary>Mirrors <see cref="Rendering.BloodDripEmitterFactory.CreateForWounds"/> mid intensity.</summary>
    static void ApplyBloodDrip(ParticleGraphicsTestSettings s)
    {
        const float intensity = 1.2f;
        const float woundBaseEmissionRate = 8f;
        const float woundBaseSpeed = 15f;
        const float woundLifespanSec = 0.6f;
        const float woundStartSize = 1.5f;
        const float woundFinishSize = 2.5f;
        const uint woundMaxParticles = 40;

        s.EmitterType = ParticleEmitterType.Gravity;
        s.InfiniteDuration = true;
        s.DurationSeconds = 1f;
        s.MaxParticles = woundMaxParticles;
        s.EmissionRate = woundBaseEmissionRate * intensity;
        s.Speed = woundBaseSpeed * intensity;
        s.SpeedVariance = woundBaseSpeed * 0.3f;
        s.AngleDegrees = 90f;
        s.AngleVarianceDegrees = 30f;
        s.GravityX = 0f;
        s.GravityY = 10f;
        s.RadialAcceleration = 0f;
        s.RadialAccelVariance = 0f;
        s.TangentialAcceleration = 0f;
        s.TangentialAccelVariance = 0f;
        s.ParticleLifespan = woundLifespanSec;
        s.ParticleLifespanVariance = 0.15f;
        s.SourcePositionVarianceX = 6f;
        s.SourcePositionVarianceY = 6f;
        s.SimulateInWorldSpace = true;
        s.BlendPresetIndex = 0;

        s.BaseStartParticleSize = woundStartSize * intensity;
        s.BaseStartParticleSizeVariance = 0.6f;
        s.BaseFinishParticleSize = woundFinishSize * intensity;
        s.BaseFinishParticleSizeVariance = 0.8f;

        var bloodPacked = 0xFF0000FFu;
        var r = (int)((bloodPacked >> 24) & 0xFF);
        var g = (int)((bloodPacked >> 16) & 0xFF);
        var b = (int)((bloodPacked >> 8) & 0xFF);
        s.StartColor = new Color(r, g, b, 180);
        s.FinishColor = new Color(r, g, b, 0);
        s.StartColorVariance = new Color(15, 8, 8, 40);
        s.FinishColorVariance = new Color(8, 4, 4, 15);

        s.RotationStartDegrees = 0f;
        s.RotationStartVarianceDegrees = 0f;
        s.RotationEndDegrees = 0f;
        s.RotationEndVarianceDegrees = 0f;

        s.RadialMaxRadius = 100f;
        s.RadialMaxRadiusVariance = 0f;
        s.RadialMinRadius = 10f;
        s.RadialMinRadiusVariance = 0f;
        s.RotatePerSecondDegrees = 360f;
        s.RotatePerSecondVarianceDegrees = 0f;

        s.StartPresetIndex = 0;
        s.FinishPresetIndex = 0;
        s.SameFinishAsStart = false;
    }

    /// <summary>Mirrors <see cref="Rendering.BloodHitBurstFactory.Create"/> for a medium cut hit.</summary>
    static void ApplyHitBurst(ParticleGraphicsTestSettings s)
    {
        const int particleCount = 20;
        const float sizeMul = 1.2f;
        const float speedMul = 1.0f;
        const float lifespan = 0.45f;
        const float burstSpeed = 60f;

        var ratioBoost = (float)Math.Clamp(1.0 * 2.0, 0.5, 2.0);
        var count = (int)(particleCount * ratioBoost);

        s.EmitterType = ParticleEmitterType.Gravity;
        s.InfiniteDuration = false;
        s.DurationSeconds = 0.05f;
        s.MaxParticles = (uint)Math.Min(count + 10, 100);
        s.EmissionRate = count / 0.05f;
        s.Speed = burstSpeed * speedMul;
        s.SpeedVariance = burstSpeed * 0.5f;
        s.AngleDegrees = 0f;
        s.AngleVarianceDegrees = 180f;
        s.GravityX = 0f;
        s.GravityY = 30f;
        s.RadialAcceleration = 0f;
        s.RadialAccelVariance = 0f;
        s.TangentialAcceleration = 0f;
        s.TangentialAccelVariance = 0f;
        s.ParticleLifespan = lifespan;
        s.ParticleLifespanVariance = 0.12f;
        s.SourcePositionVarianceX = 3f;
        s.SourcePositionVarianceY = 3f;
        s.SimulateInWorldSpace = true;
        s.BlendPresetIndex = 0;

        s.BaseStartParticleSize = 2.0f * sizeMul;
        s.BaseStartParticleSizeVariance = 1.0f;
        s.BaseFinishParticleSize = 3.5f * sizeMul;
        s.BaseFinishParticleSizeVariance = 1.2f;

        var bloodPacked = 0xFF0000FFu;
        var r = (int)((bloodPacked >> 24) & 0xFF);
        var g = (int)((bloodPacked >> 16) & 0xFF);
        var b = (int)((bloodPacked >> 8) & 0xFF);
        s.StartColor = new Color(r, g, b, 220);
        s.FinishColor = new Color(Math.Max(0, r - 30), Math.Max(0, g - 30), Math.Max(0, b - 30), 0);
        s.StartColorVariance = new Color(20, 10, 10, 30);
        s.FinishColorVariance = new Color(10, 5, 5, 20);

        s.RotationStartDegrees = 0f;
        s.RotationStartVarianceDegrees = 0f;
        s.RotationEndDegrees = 0f;
        s.RotationEndVarianceDegrees = 0f;

        s.RadialMaxRadius = 100f;
        s.RadialMinRadius = 10f;
        s.RotatePerSecondDegrees = 360f;

        s.StartPresetIndex = 0;
        s.FinishPresetIndex = 0;
        s.SameFinishAsStart = false;
    }

    static void ApplyRadialRing(ParticleGraphicsTestSettings s)
    {
        s.EmitterType = ParticleEmitterType.Radial;
        s.InfiniteDuration = true;
        s.DurationSeconds = 1f;
        s.MaxParticles = 120;
        s.EmissionRate = 35f;
        s.Speed = 0f;
        s.SpeedVariance = 0f;
        s.AngleDegrees = 0f;
        s.AngleVarianceDegrees = 0f;
        s.GravityX = 0f;
        s.GravityY = 0f;
        s.RadialAcceleration = 0f;
        s.RadialAccelVariance = 0f;
        s.TangentialAcceleration = 0f;
        s.TangentialAccelVariance = 0f;
        s.ParticleLifespan = 2f;
        s.ParticleLifespanVariance = 0.3f;
        s.SourcePositionVarianceX = 2f;
        s.SourcePositionVarianceY = 2f;
        s.SimulateInWorldSpace = false;
        s.BlendPresetIndex = 1;

        s.BaseStartParticleSize = 6f;
        s.BaseStartParticleSizeVariance = 1f;
        s.BaseFinishParticleSize = 2f;
        s.BaseFinishParticleSizeVariance = 0.5f;

        s.StartColor = new Color(100, 200, 255, 220);
        s.FinishColor = new Color(100, 200, 255, 0);
        s.StartColorVariance = new Color(20, 20, 20, 40);
        s.FinishColorVariance = new Color(10, 10, 10, 20);

        s.RotationStartDegrees = 0f;
        s.RotationStartVarianceDegrees = 180f;
        s.RotationEndDegrees = 360f;
        s.RotationEndVarianceDegrees = 60f;

        s.RadialMaxRadius = 80f;
        s.RadialMaxRadiusVariance = 15f;
        s.RadialMinRadius = 25f;
        s.RadialMinRadiusVariance = 5f;
        s.RotatePerSecondDegrees = 120f;
        s.RotatePerSecondVarianceDegrees = 30f;

        s.StartPresetIndex = 5;
        s.FinishPresetIndex = 5;
        s.SameFinishAsStart = false;
    }
}
