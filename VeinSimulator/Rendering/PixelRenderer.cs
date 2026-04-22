using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Nez;
using VeinSimulator.Simulation;

namespace VeinSimulator.Rendering
{
    /// <summary>
    /// Renders a <see cref="ParticleGrid{T}"/> as a full-screen texture where
    /// each grid cell maps to exactly one pixel.  A single Texture2D is updated
    /// every frame and drawn in one draw call for maximum throughput.
    /// </summary>
    public class PixelRenderer : RenderableComponent
    {
        private Texture2D _texture;
        private readonly Color[] _colorBuffer;
        private readonly int _width;
        private readonly int _height;

        public override float Width => _width;
        public override float Height => _height;

        public PixelRenderer(int width, int height)
        {
            _width = width;
            _height = height;
            _colorBuffer = new Color[width * height];
        }

        public override void OnAddedToEntity()
        {
            base.OnAddedToEntity();
            _texture = new Texture2D(Core.GraphicsDevice, _width, _height);
        }

        public void UpdateFromGrid<T>(ParticleGrid<T> grid, Color occupiedColor, Color emptyColor) where T : struct
        {
            int total = _width * _height;
            for (int i = 0; i < total; i++)
            {
                _colorBuffer[i] = grid.IsOccupiedByIndex(i) ? occupiedColor : emptyColor;
            }
            _texture.SetData(_colorBuffer);
        }

        public override void Render(Batcher batcher, Camera camera)
        {
            if (_texture != null)
                batcher.Draw(_texture, Vector2.Zero);
        }

        public override void OnRemovedFromEntity()
        {
            _texture?.Dispose();
            base.OnRemovedFromEntity();
        }
    }
}
