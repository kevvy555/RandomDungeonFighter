using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using Nez.Particles;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Creates and configures Nez <see cref="ParticleEmitter"/> instances for
/// blood drip particles that flow along the room's floor direction at the
/// leading edge of a blood pool.
/// </summary>
internal static class BloodDripEmitterFactory
{
    private const uint DefaultMaxParticles = 500;
    private const float AngleVarianceDeg = 30f;
    private const float ParticleLifespanSec = 1f;
    private const float VisualScaleCap = 3.04f;
    private const float BaseStartParticleSize = 0.2f;
    private const float BaseStartParticleSizeVariance = 0f;
    private const float BaseFinishParticleSizeMin = 2.4f;
    private const float BaseFinishParticleSizeMax = 36.8f;
    private const float BaseFinishParticleSizeVariance = 0f;
    private const float EmissionRateMin = 6f;
    private const float EmissionRateMax = 64f;
    private const float SpeedMin = 8f;
    private const float SpeedMax = 20f;
    private const float SpawnSpreadXMin = 1.2f;
    private const float SpawnSpreadXMax = 11.5f;
    private const float SpawnSpreadYMin = 1.2f;
    private const float SpawnSpreadYMax = 10f;
    private const float MaxExpectedFlowRateLitresPerSec = 0.12f;

    /// <summary>
    /// Creates a configured <see cref="ParticleEmitter"/> and its config for blood drip particles.
    /// The caller must add the emitter to a Nez <see cref="Nez.Entity"/>.
    /// The returned config reference can be mutated each frame to adjust emission rate.
    /// </summary>
    public static (ParticleEmitter Emitter, ParticleEmitterConfig Config) Create(
        uint bloodColorPacked,
        float flowDirX, float flowDirY,
        double initialFlowRateLitresPerSec)
    {
        var r = (int)((bloodColorPacked >> 24) & 0xFF);
        var g = (int)((bloodColorPacked >> 16) & 0xFF);
        var b = (int)((bloodColorPacked >> 8) & 0xFF);

        var startColor = new Color(r, g, b, 200);
        var finishColor = new Color(r, g, b, 0);

        var flowAngle = MathF.Atan2(flowDirY, flowDirX);
        var angleDeg = MathHelper.ToDegrees(flowAngle);

        var config = new ParticleEmitterConfig
        {
            EmitterType = ParticleEmitterType.Gravity,
            Duration = -1f,
            MaxParticles = DefaultMaxParticles,
            EmissionRate = EmissionRateMin,
            Speed = SpeedMin,
            SpeedVariance = 0f,

            Angle = angleDeg,
            AngleVariance = AngleVarianceDeg,

            Gravity = new Vector2(7f, 368f),

            StartColor = startColor,
            StartColorVariance = new Color(15, 8, 8, 40),
            FinishColor = finishColor,
            FinishColorVariance = new Color(8, 4, 4, 15),

            StartParticleSize = BaseStartParticleSize,
            StartParticleSizeVariance = BaseStartParticleSizeVariance,
            FinishParticleSize = BaseFinishParticleSizeMin,
            FinishParticleSizeVariance = BaseFinishParticleSizeVariance,

            ParticleLifespan = ParticleLifespanSec,
            ParticleLifespanVariance = 0f,

            SourcePositionVariance = new Vector2(SpawnSpreadXMin, SpawnSpreadYMin),

            SimulateInWorldSpace = true,

            BlendFuncSource = Blend.SourceAlpha,
            BlendFuncDestination = Blend.InverseSourceAlpha
        };

        ApplyFlowDrivenTuning(config, initialFlowRateLitresPerSec, 0, 0);

        var emitter = new ParticleEmitter(config, playOnAwake: false);
        ApplyCollisionDefaults(ref emitter.CollisionConfig);
        emitter.CollisionConfig.Enabled = true;
        return (emitter, config);
    }

    /// <summary>
    /// Adjusts the emission rate and speed of an emitter's config based on the
    /// current drain ratio (1.0 = full, 0.0 = empty). Call each frame.
    /// </summary>
    public static void UpdateDrainRate(ParticleEmitterConfig config, double flowRateLitresPerSec)
    {
        ApplyFlowDrivenTuning(config, flowRateLitresPerSec, 0, 0);
    }

    // ── Wound-based drip emitters (smaller than severed-limb drips) ──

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

        var config = new ParticleEmitterConfig
        {
            EmitterType = ParticleEmitterType.Gravity,
            Duration = -1f,
            MaxParticles = DefaultMaxParticles,
            EmissionRate = EmissionRateMin,

            Speed = SpeedMin,
            SpeedVariance = 0f,

            Angle = angleDeg,
            AngleVariance = 30f,

            Gravity = new Vector2(0f, 10f),

            StartColor = startColor,
            StartColorVariance = new Color(15, 8, 8, 40),
            FinishColor = finishColor,
            FinishColorVariance = new Color(8, 4, 4, 15),

            StartParticleSize = BaseStartParticleSize,
            StartParticleSizeVariance = BaseStartParticleSizeVariance,
            FinishParticleSize = BaseFinishParticleSizeMin,
            FinishParticleSizeVariance = BaseFinishParticleSizeVariance,

            ParticleLifespan = ParticleLifespanSec,
            ParticleLifespanVariance = 0f,

            SourcePositionVariance = new Vector2(SpawnSpreadXMin, SpawnSpreadYMin),

            SimulateInWorldSpace = true,

            BlendFuncSource = Blend.SourceAlpha,
            BlendFuncDestination = Blend.InverseSourceAlpha
        };

        ApplyFlowDrivenTuning(config, bleedRateLitresPerSec, cutCount, deepWoundCount);

        var emitter = new ParticleEmitter(config, playOnAwake: false);
        ApplyCollisionDefaults(ref emitter.CollisionConfig);
        emitter.CollisionConfig.Enabled = true;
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
        ApplyFlowDrivenTuning(config, bleedRateLitresPerSec, cutCount, deepWoundCount);
    }

    private static void ApplyFlowDrivenTuning(ParticleEmitterConfig config, double bleedRate, int cuts, int deepWounds)
    {
        var visualScale = VisualScaleCap;
        var flowT = ComputeFlowT(bleedRate, cuts, deepWounds);
        var baseFinish = MathHelper.Lerp(BaseFinishParticleSizeMin, BaseFinishParticleSizeMax, flowT);
        var speed = MathHelper.Lerp(SpeedMin, SpeedMax, flowT);
        var spreadX = MathHelper.Lerp(SpawnSpreadXMin, SpawnSpreadXMax, flowT);
        var spreadY = MathHelper.Lerp(SpawnSpreadYMin, SpawnSpreadYMax, flowT);
        var emission = MathHelper.Lerp(EmissionRateMin, EmissionRateMax, flowT);

        config.EmissionRate = emission;
        config.Speed = speed;
        config.SpeedVariance = speed * 0.1f;
        config.SourcePositionVariance = new Vector2(spreadX, spreadY);
        config.StartParticleSize = BaseStartParticleSize * visualScale;
        config.StartParticleSizeVariance = BaseStartParticleSizeVariance * visualScale;
        config.FinishParticleSize = baseFinish * visualScale;
        config.FinishParticleSizeVariance = BaseFinishParticleSizeVariance * visualScale;
    }

    private static float ComputeFlowT(double bleedRate, int cuts, int deepWounds)
    {
        var rateT = (float)Math.Clamp(bleedRate / MaxExpectedFlowRateLitresPerSec, 0.0, 1.0);
        var woundAmplifier = 1f + cuts * 0.04f + deepWounds * 0.12f;
        return Math.Clamp(rateT * woundAmplifier, 0f, 1f);
    }

    private static void ApplyCollisionDefaults(ref ParticleCollisionConfig collision)
    {
        collision.RadiusScale = 0.8f;
        collision.Elasticity = 0.55f;
        collision.Friction = 0.45f;
        collision.LifetimeLoss = 0f;
        collision.MinKillSpeedSquared = 0f;
        collision.Gravity = new Vector2(294f, 522f);
        collision.CollidesWithLayers = -1;
    }
}
