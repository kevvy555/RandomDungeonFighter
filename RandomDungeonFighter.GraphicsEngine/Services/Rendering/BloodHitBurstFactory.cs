using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez.Particles;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Creates one-shot Nez <see cref="ParticleEmitter"/> bursts for combat hit impacts.
/// Particle count and spread scale with wound severity and damage ratio.
/// </summary>
internal static class BloodHitBurstFactory
{
    private const float BurstSpeed = 60f;
    private const float LifespanSec = 0.45f;

    /// <summary>
    /// Creates a one-shot burst emitter for a combat hit impact.
    /// The emitter fires all particles immediately and stops.
    /// </summary>
    public static (ParticleEmitter Emitter, ParticleEmitterConfig Config) Create(
        uint bloodColorPacked,
        double damageRatio,
        WoundSeverity woundType)
    {
        var r = (int)((bloodColorPacked >> 24) & 0xFF);
        var g = (int)((bloodColorPacked >> 16) & 0xFF);
        var b = (int)((bloodColorPacked >> 8) & 0xFF);

        var startColor = new Color(r, g, b, 220);
        var finishColor = new Color(
            Math.Max(0, r - 30),
            Math.Max(0, g - 30),
            Math.Max(0, b - 30),
            0);

        var (particleCount, sizeMul, speedMul, lifespan) = woundType switch
        {
            WoundSeverity.DeepWound => (40, 1.6f, 1.4f, 0.55f),
            WoundSeverity.Cut => (20, 1.2f, 1.0f, 0.45f),
            _ => (8, 0.8f, 0.7f, 0.35f)
        };

        var ratioBoost = (float)Math.Clamp(damageRatio * 2.0, 0.5, 2.0);
        particleCount = (int)(particleCount * ratioBoost);

        var config = new ParticleEmitterConfig
        {
            EmitterType = ParticleEmitterType.Gravity,
            Duration = 0.05f,
            MaxParticles = (uint)Math.Min(particleCount + 10, 100),
            EmissionRate = particleCount / 0.05f,

            Speed = BurstSpeed * speedMul,
            SpeedVariance = BurstSpeed * 0.5f,

            Angle = 0f,
            AngleVariance = 180f,

            Gravity = new Vector2(0f, 30f),

            StartColor = startColor,
            StartColorVariance = new Color(20, 10, 10, 30),
            FinishColor = finishColor,
            FinishColorVariance = new Color(10, 5, 5, 20),

            StartParticleSize = 2.0f * sizeMul,
            StartParticleSizeVariance = 1.0f,
            FinishParticleSize = 3.5f * sizeMul,
            FinishParticleSizeVariance = 1.2f,

            ParticleLifespan = lifespan,
            ParticleLifespanVariance = 0.12f,

            SourcePositionVariance = new Vector2(3f, 3f),

            SimulateInWorldSpace = true,

            BlendFuncSource = Blend.SourceAlpha,
            BlendFuncDestination = Blend.InverseSourceAlpha
        };

        var emitter = new ParticleEmitter(config, playOnAwake: false);
        return (emitter, config);
    }
}
