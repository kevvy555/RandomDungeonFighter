using Microsoft.Xna.Framework;
using Nez;
using VeinSimulator.Scenes;

namespace VeinSimulator
{
    public class Game1 : Core
    {
        public Game1() : base(
            width: 1280,
            height: 720,
            isFullScreen: false,
            windowTitle: "Vein Machine Simulator",
            contentDirectory: "Content"
        )
        {
        }

        protected override void Initialize()
        {
            base.Initialize();
            ExitOnEscapeKeypress = false;
            IsMouseVisible = true;
            GoToSimulator();
        }

        private void GoToSimulator()
        {
            Scene = new SimulatorScene(onVeinSimulator: GoToVeinAnimation, onWaterSimulator: GoToWaterSimulator);
        }

        private void GoToVeinAnimation()
        {
            Scene = new VeinAnimationScene(onBack: GoToSimulator);
        }

        private void GoToWaterSimulator()
        {
            Scene = new WaterSimulatorScene(onBack: GoToSimulator);
        }
    }
}
