using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez.Particles;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Creates and configures Nez <see cref="ParticleEmitter"/> instances for
/// blood drip particles that flow along the room's floor direction at the
/// leading edge of a blood pool.
/// </summary>
internal static class BloodDripEmitterFactory
{
    private const float BaseEmissionRate = 30f;
    private const float BaseSpeed = 40f;
    private const float LifespanSec = 0.8f;
    private const float StartSize = 2.5f;
    private const float FinishSize = 4f;
    private const uint DefaultMaxParticles = 80;
    private const float AngleVarianceDeg = 15f;

    /// <summary>
    /// Creates a configured <see cref="ParticleEmitter"/> and its config for blood drip particles.
    /// The caller must add the emitter to a Nez <see cref="Nez.Entity"/>.
    /// The returned config reference can be mutated each frame to adjust emission rate.
    /// </summary>
    public static (ParticleEmitter Emitter, ParticleEmitterConfig Config) Create(
        uint bloodColorPacked,
        float flowDirX, float flowDirY,
        double initialBloodLitres)
    {
        var r = (int)((bloodColorPacked >> 24) & 0xFF);
        var g = (int)((bloodColorPacked >> 16) & 0xFF);
        var b = (int)((bloodColorPacked >> 8) & 0xFF);

        var startColor = new Color(r, g, b, 200);
        var finishColor = new Color(r, g, b, 0);

        var flowAngle = MathF.Atan2(flowDirY, flowDirX);
        var angleDeg = MathHelper.ToDegrees(flowAngle);

        var intensityScale = (float)Math.Clamp(initialBloodLitres / 0.5, 0.2, 3.0);

        var config = new ParticleEmitterConfig
        {
            EmitterType = ParticleEmitterType.Gravity,
            Duration = -1f,
            MaxParticles = DefaultMaxParticles,
            EmissionRate = BaseEmissionRate * intensityScale,

            Speed = BaseSpeed * intensityScale,
            SpeedVariance = BaseSpeed * 0.3f,

            Angle = angleDeg,
            AngleVariance = AngleVarianceDeg,

            Gravity = new Vector2(flowDirX * 20f, flowDirY * 20f),

            StartColor = startColor,
            StartColorVariance = new Color(20, 12, 12, 40),
            FinishColor = finishColor,
            FinishColorVariance = new Color(10, 6, 6, 15),

            StartParticleSize = StartSize * intensityScale,
            StartParticleSizeVariance = 1f,
            FinishParticleSize = FinishSize * intensityScale,
            FinishParticleSizeVariance = 1.5f,

            ParticleLifespan = LifespanSec,
            ParticleLifespanVariance = 0.2f,

            SourcePositionVariance = new Vector2(4f, 4f),

            SimulateInWorldSpace = true,

            BlendFuncSource = Blend.SourceAlpha,
            BlendFuncDestination = Blend.InverseSourceAlpha
        };

        var emitter = new ParticleEmitter(config, playOnAwake: false);
        return (emitter, config);
    }

    /// <summary>
    /// Adjusts the emission rate and speed of an emitter's config based on the
    /// current drain ratio (1.0 = full, 0.0 = empty). Call each frame.
    /// </summary>
    public static void UpdateDrainRate(ParticleEmitterConfig config, double remainingRatio, double initialBloodLitres)
    {
        var intensityScale = (float)Math.Clamp(initialBloodLitres / 0.5, 0.2, 3.0);
        var ratioF = (float)Math.Max(remainingRatio, 0.0);

        config.EmissionRate = BaseEmissionRate * intensityScale * ratioF;
        config.Speed = BaseSpeed * intensityScale * (0.3f + 0.7f * ratioF);
    }

    // ── Wound-based drip emitters (smaller than severed-limb drips) ──

    private const float WoundBaseEmissionRate = 8f;
    private const float WoundBaseSpeed = 15f;
    private const float WoundLifespanSec = 0.6f;
    private const float WoundStartSize = 1.5f;
    private const float WoundFinishSize = 2.5f;
    private const uint WoundMaxParticles = 40;

    /// <summary>
    /// Creates a drip emitter for wound bleeding on a living creature.
    /// Produces fewer, smaller particles than the severed-limb version.
    /// </summary>
    public static (ParticleEmitter Emitter, ParticleEmitterConfig Config) CreateForWounds(
        uint bloodColorPacked,
        float flowDirX, float flowDirY,
        double bleedRateLitresPerSec,
        int cutCount, int deepWoundCount)
    {
        var r = (int)((bloodColorPacked >> 24) & 0xFF);
        var g = (int)((bloodColorPacked >> 16) & 0xFF);
        var b = (int)((bloodColorPacked >> 8) & 0xFF);

        var startColor = new Color(r, g, b, 180);
        var finishColor = new Color(r, g, b, 0);

        var flowAngle = MathF.Atan2(flowDirY, flowDirX);
        var angleDeg = MathHelper.ToDegrees(flowAngle);

        var intensity = ComputeWoundIntensity(bleedRateLitresPerSec, cutCount, deepWoundCount);

        var config = new ParticleEmitterConfig
        {
            EmitterType = ParticleEmitterType.Gravity,
            Duration = -1f,
            MaxParticles = WoundMaxParticles,
            EmissionRate = WoundBaseEmissionRate * intensity,

            Speed = WoundBaseSpeed * intensity,
            SpeedVariance = WoundBaseSpeed * 0.3f,

            Angle = angleDeg,
            AngleVariance = 30f,

            Gravity = new Vector2(0f, 10f),

            StartColor = startColor,
            StartColorVariance = new Color(15, 8, 8, 40),
            FinishColor = finishColor,
            FinishColorVariance = new Color(8, 4, 4, 15),

            StartParticleSize = WoundStartSize * intensity,
            StartParticleSizeVariance = 0.6f,
            FinishParticleSize = WoundFinishSize * intensity,
            FinishParticleSizeVariance = 0.8f,

            ParticleLifespan = WoundLifespanSec,
            ParticleLifespanVariance = 0.15f,

            SourcePositionVariance = new Vector2(6f, 6f),

            SimulateInWorldSpace = true,

            BlendFuncSource = Blend.SourceAlpha,
            BlendFuncDestination = Blend.InverseSourceAlpha
        };

        var emitter = new ParticleEmitter(config, playOnAwake: false);
        return (emitter, config);
    }

    /// <summary>
    /// Updates a wound drip emitter each frame based on current bleed rate and wound counts.
    /// </summary>
    public static void UpdateForWounds(
        ParticleEmitterConfig config,
        double bleedRateLitresPerSec,
        int cutCount, int deepWoundCount)
    {
        var intensity = ComputeWoundIntensity(bleedRateLitresPerSec, cutCount, deepWoundCount);
        config.EmissionRate = WoundBaseEmissionRate * intensity;
        config.Speed = WoundBaseSpeed * intensity;
        config.StartParticleSize = WoundStartSize * intensity;
        config.FinishParticleSize = WoundFinishSize * intensity;
    }

    private static float ComputeWoundIntensity(double bleedRate, int cuts, int deepWounds)
    {
        var woundFactor = cuts * 0.15f + deepWounds * 0.5f;
        var rateFactor = (float)Math.Clamp(bleedRate / 0.03, 0.1, 1.0);
        return Math.Clamp(woundFactor + rateFactor, 0.1f, 3.0f);
    }
}
