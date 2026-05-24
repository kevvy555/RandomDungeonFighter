using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using System.Collections.Generic;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Manages the collection of active floating text entries — spawn, tick, and draw.
/// </summary>
internal sealed class FloatingTextManager
{
    private readonly List<FloatingTextEntry> _entries = new();
    private bool _driftLeft;

    public SpriteFont? Font { get; set; }

    /// <summary>
    /// Spawns a floating text entry at the given screen position.
    /// </summary>
    public void Spawn(string text, Vector2 position, float lifetime = 1.2f, bool? driftLeft = null)
    {
        var drift = driftLeft ?? _driftLeft;
        _entries.Add(new FloatingTextEntry
        {
            Text = text,
            Position = position,
            Lifetime = lifetime,
            DriftLeft = drift
        });
        if (driftLeft is null)
            _driftLeft = !_driftLeft;
    }

    /// <summary>
    /// Ticks down lifetimes, drifts positions, and removes expired entries.
    /// </summary>
    public void Update()
    {
        var dt = Time.DeltaTime;

        for (var i = _entries.Count - 1; i >= 0; i--)
        {
            var ft = _entries[i];
            ft.Lifetime -= dt;
            if (ft.Lifetime <= 0f)
            {
                _entries.RemoveAt(i);
                continue;
            }

            var driftX = FloatingTextPolicy.ComputeHorizontalDrift(dt, ft.DriftLeft);
            ft.Position += new Vector2(driftX, FloatingTextPolicy.ComputeVerticalRise(dt));
            _entries[i] = ft;
        }
    }

    /// <summary>
    /// Draws all active floating text entries.
    /// </summary>
    public void Draw(SpriteBatch sb)
    {
        if (Font is null || _entries.Count == 0)
            return;

        const float textScale = 0.65f;

        sb.Begin(samplerState: SamplerState.PointClamp);
        foreach (var ft in _entries)
        {
            var alpha = FloatingTextPolicy.ComputeFadeAlpha(ft.Lifetime);
            var color = Color.Yellow * alpha;
            var shadowColor = Color.Black * (alpha * 0.7f);

            sb.DrawString(Font, ft.Text, ft.Position + Vector2.One, shadowColor,
                0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
            sb.DrawString(Font, ft.Text, ft.Position, color,
                0f, Vector2.Zero, textScale, SpriteEffects.None, 0f);
        }
        sb.End();
    }
}

internal struct FloatingTextEntry
{
    public string Text;
    public Vector2 Position;
    public float Lifetime;
    public bool DriftLeft;
}
