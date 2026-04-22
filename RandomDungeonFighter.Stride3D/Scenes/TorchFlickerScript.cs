using Stride.Core.Mathematics;
using Stride.Engine;
using Stride.Rendering.Lights;

namespace RandomDungeonFighter.Stride3D.Scenes;

/// <summary>
/// Adds a flickering effect to the player torch light by varying intensity
/// and position slightly each frame, simulating a real flame.
/// </summary>
public sealed class TorchFlickerScript : SyncScript
{
    private float _baseIntensity = 3f;
    private float _time;
    private LightComponent? _light;

    public override void Start()
    {
        base.Start();
        _light = Entity.Get<LightComponent>();
        if (_light != null)
            _baseIntensity = _light.Intensity;
    }

    public override void Update()
    {
        if (_light is null)
            return;

        _time += (float)Game.UpdateTime.Elapsed.TotalSeconds;

        // Combine multiple sine waves for organic flicker
        var flicker = 1f
            + 0.08f * MathF.Sin(_time * 12.3f)
            + 0.05f * MathF.Sin(_time * 7.1f + 1.3f)
            + 0.03f * MathF.Sin(_time * 23.7f + 2.7f);

        _light.Intensity = _baseIntensity * flicker;

        // Subtle position jitter around the base offset
        Entity.Transform.Position = new Vector3(
            0.03f * MathF.Sin(_time * 5.2f),
            0.5f + 0.02f * MathF.Sin(_time * 8.9f),
            0.03f * MathF.Cos(_time * 6.1f));
    }
}
