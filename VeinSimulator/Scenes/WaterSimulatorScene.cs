using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Nez;
using VeinSimulator.Rendering;
using VeinSimulator.Simulation;

namespace VeinSimulator.Scenes
{
    public class WaterSimulatorScene : Scene
    {
        private readonly Action _onBack;
        private WaterSimulation _simulation;
        private PixelRenderer _pixelRenderer;
        private WaterUIRenderer _uiRenderer;
        private MouseState _prevMouseState;
        private KeyboardState _prevKeyboardState;

        private static readonly Color WaterColor = new(30, 120, 220);
        private static readonly Color SceneBackground = new(10, 10, 15);

        public WaterSimulatorScene(Action onBack)
        {
            _onBack = onBack;
        }

        public override void Initialize()
        {
            base.Initialize();
            SetDesignResolution(Screen.Width, Screen.Height, SceneResolutionPolicy.None);
            ClearColor = SceneBackground;

            _simulation = new WaterSimulation(Screen.Width, Screen.Height);

            var waterEntity = CreateEntity("water");
            _pixelRenderer = waterEntity.AddComponent(new PixelRenderer(Screen.Width, Screen.Height));
            _pixelRenderer.RenderLayer = 1;

            var uiEntity = CreateEntity("ui");
            _uiRenderer = uiEntity.AddComponent(new WaterUIRenderer(_simulation));
            _uiRenderer.RenderLayer = 0;
        }

        public override void Update()
        {
            base.Update();

            var keyboard = Keyboard.GetState();
            var mouse = Mouse.GetState();

            if (keyboard.IsKeyDown(Keys.Escape) && _prevKeyboardState.IsKeyUp(Keys.Escape))
            {
                _onBack?.Invoke();
                return;
            }

            _simulation.Update(Time.DeltaTime);
            _pixelRenderer.UpdateFromGrid(_simulation.Grid, WaterColor, SceneBackground);

            _uiRenderer.UpdateHover(new Vector2(mouse.X, mouse.Y));

            if (mouse.LeftButton == ButtonState.Pressed && _prevMouseState.LeftButton == ButtonState.Released)
            {
                if (_uiRenderer.IsIncreaseHovered)
                    _simulation.FlowRate = Math.Min(_simulation.FlowRate + 5, WaterSimulation.MaxFlowRate);
                else if (_uiRenderer.IsDecreaseHovered)
                    _simulation.FlowRate = Math.Max(_simulation.FlowRate - 5, WaterSimulation.MinFlowRate);
                else if (_uiRenderer.IsResetHovered)
                    _simulation.Reset();
            }

            _prevMouseState = mouse;
            _prevKeyboardState = keyboard;
        }
    }

    public class WaterUIRenderer : RenderableComponent
    {
        private readonly WaterSimulation _simulation;

        public override float Width => Screen.Width;
        public override float Height => Screen.Height;

        private const float BtnWidth = 40f;
        private const float BtnHeight = 30f;
        private const float ResetWidth = 60f;
        private const float Margin = 10f;

        private RectangleF _decreaseBounds;
        private RectangleF _increaseBounds;
        private RectangleF _resetBounds;

        public bool IsIncreaseHovered { get; private set; }
        public bool IsDecreaseHovered { get; private set; }
        public bool IsResetHovered { get; private set; }

        private static readonly Color PanelBg = new(20, 20, 30, 200);
        private static readonly Color BtnNormal = new(45, 65, 125);
        private static readonly Color BtnHover = new(70, 100, 190);
        private static readonly Color BorderNormal = new(80, 105, 170);
        private static readonly Color BorderHover = new(140, 175, 255);
        private static readonly Color TextColor = new(220, 220, 235);
        private static readonly Color HintColor = new(140, 140, 165);

        public WaterUIRenderer(WaterSimulation simulation)
        {
            _simulation = simulation;
        }

        public void UpdateHover(Vector2 mousePos)
        {
            float px = Margin;
            float py = Margin + 18;

            _decreaseBounds = new RectangleF(px, py, BtnWidth, BtnHeight);
            _increaseBounds = new RectangleF(px + BtnWidth + 8, py, BtnWidth, BtnHeight);
            _resetBounds = new RectangleF(px + (BtnWidth + 8) * 2, py, ResetWidth, BtnHeight);

            IsDecreaseHovered = _decreaseBounds.Contains(mousePos);
            IsIncreaseHovered = _increaseBounds.Contains(mousePos);
            IsResetHovered = _resetBounds.Contains(mousePos);
        }

        public override void Render(Batcher batcher, Camera camera)
        {
            var font = Graphics.Instance.BitmapFont;

            DrawFilledRect(batcher, new RectangleF(Margin - 4, Margin - 4, 280, 56), PanelBg);

            batcher.DrawString(font, $"Flow: {_simulation.FlowRate}",
                new Vector2(Margin, Margin), TextColor);

            DrawButton(batcher, _decreaseBounds, "[-]", IsDecreaseHovered);
            DrawButton(batcher, _increaseBounds, "[+]", IsIncreaseHovered);
            DrawButton(batcher, _resetBounds, "Reset", IsResetHovered);

            batcher.DrawString(font, $"Particles: {_simulation.Grid.Count}",
                new Vector2(Screen.Width - 160, Margin), HintColor);

            batcher.DrawString(font, "[Esc] Back",
                new Vector2(Screen.Width - 160, Margin + 16), HintColor);
        }

        private void DrawButton(Batcher batcher, RectangleF bounds, string label, bool hovered)
        {
            var font = Graphics.Instance.BitmapFont;
            DrawFilledRect(batcher, bounds, hovered ? BtnHover : BtnNormal);

            var border = hovered ? BorderHover : BorderNormal;
            float bx = bounds.X, by = bounds.Y, bw = bounds.Width, bh = bounds.Height;
            batcher.DrawLine(new Vector2(bx, by), new Vector2(bx + bw, by), border, 1f);
            batcher.DrawLine(new Vector2(bx + bw, by), new Vector2(bx + bw, by + bh), border, 1f);
            batcher.DrawLine(new Vector2(bx + bw, by + bh), new Vector2(bx, by + bh), border, 1f);
            batcher.DrawLine(new Vector2(bx, by + bh), new Vector2(bx, by), border, 1f);

            batcher.DrawString(font, label, new Vector2(bx + 6, by + 8), Color.White);
        }

        private static void DrawFilledRect(Batcher batcher, RectangleF rect, Color color)
        {
            float step = 2f;
            for (float fy = rect.Y; fy <= rect.Y + rect.Height; fy += step)
                batcher.DrawLine(new Vector2(rect.X, fy), new Vector2(rect.X + rect.Width, fy), color, step);
        }
    }
}
