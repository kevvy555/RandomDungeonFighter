using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Nez;

namespace VeinSimulator.Scenes
{
    public class SimulatorScene : Scene
    {
        private readonly Action _onVeinSimulator;
        private SimulatorMenuRenderer _renderer;
        private MouseState _prevMouseState;

        public SimulatorScene(Action onVeinSimulator)
        {
            _onVeinSimulator = onVeinSimulator;
        }

        public override void Initialize()
        {
            base.Initialize();
            SetDesignResolution(Screen.Width, Screen.Height, SceneResolutionPolicy.None);
            ClearColor = new Color(30, 30, 40);

            var entity = CreateEntity("menu");
            _renderer = entity.AddComponent(new SimulatorMenuRenderer());
        }

        public override void Update()
        {
            base.Update();

            var mouse = Mouse.GetState();
            _renderer.UpdateHover(new Vector2(mouse.X, mouse.Y));

            if (mouse.LeftButton == ButtonState.Pressed && _prevMouseState.LeftButton == ButtonState.Released)
            {
                if (_renderer.IsButtonHovered)
                    _onVeinSimulator?.Invoke();
            }

            _prevMouseState = mouse;
        }
    }

    public class SimulatorMenuRenderer : RenderableComponent
    {
        public override float Width => Screen.Width;
        public override float Height => Screen.Height;

        private const float ButtonWidth = 300f;
        private const float ButtonHeight = 56f;

        private RectangleF _buttonBounds;
        public bool IsButtonHovered { get; private set; }

        private static readonly Color BackgroundColor = new(30, 30, 40);
        private static readonly Color ButtonNormal = new(45, 65, 125);
        private static readonly Color ButtonHover = new(70, 100, 190);
        private static readonly Color ButtonBorderNormal = new(80, 105, 170);
        private static readonly Color ButtonBorderHover = new(140, 175, 255);
        private static readonly Color TitleColor = new(220, 220, 235);
        private static readonly Color SubtitleColor = new(140, 140, 165);
        private static readonly Color ButtonTextColor = Color.White;

        public void UpdateHover(Vector2 mousePos)
        {
            float bx = Screen.Width / 2f - ButtonWidth / 2f;
            float by = Screen.Height / 2f - ButtonHeight / 2f;
            _buttonBounds = new RectangleF(bx, by, ButtonWidth, ButtonHeight);
            IsButtonHovered = _buttonBounds.Contains(mousePos);
        }

        public override void Render(Batcher batcher, Camera camera)
        {
            var font = Graphics.Instance.BitmapFont;
            float cx = Screen.Width / 2f;
            float cy = Screen.Height / 2f;

            // Title
            string title = "Vein Machine Simulator";
            batcher.DrawString(font, title, new Vector2(cx - 84, cy - 110), TitleColor);

            // Subtitle
            string subtitle = "Select a simulation:";
            batcher.DrawString(font, subtitle, new Vector2(cx - 64, cy - 80), SubtitleColor);

            // Button fill (horizontal lines)
            DrawFilledRect(batcher, _buttonBounds, IsButtonHovered ? ButtonHover : ButtonNormal);

            // Button border
            var borderColor = IsButtonHovered ? ButtonBorderHover : ButtonBorderNormal;
            float x = _buttonBounds.X, y = _buttonBounds.Y, w = _buttonBounds.Width, h = _buttonBounds.Height;
            batcher.DrawLine(new Vector2(x, y), new Vector2(x + w, y), borderColor, 2f);
            batcher.DrawLine(new Vector2(x + w, y), new Vector2(x + w, y + h), borderColor, 2f);
            batcher.DrawLine(new Vector2(x + w, y + h), new Vector2(x, y + h), borderColor, 2f);
            batcher.DrawLine(new Vector2(x, y + h), new Vector2(x, y), borderColor, 2f);

            // Button label
            string label = "Vein Simulator";
            batcher.DrawString(font, label, new Vector2(cx - 46, cy - 6), ButtonTextColor);

            // Hint
            batcher.DrawString(font, "[Esc] Quit", new Vector2(cx - 28, cy + ButtonHeight + 20), SubtitleColor);
        }

        private static void DrawFilledRect(Batcher batcher, RectangleF rect, Color color)
        {
            float step = 2f;
            for (float fy = rect.Y; fy <= rect.Y + rect.Height; fy += step)
                batcher.DrawLine(new Vector2(rect.X, fy), new Vector2(rect.X + rect.Width, fy), color, step);
        }
    }
}
