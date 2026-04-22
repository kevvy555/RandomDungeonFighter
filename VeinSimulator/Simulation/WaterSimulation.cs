using System;
using VeinSimulator.Physics;

namespace VeinSimulator.Simulation
{
    /// <summary>
    /// Simulates water behaviour using a cellular automaton on a pixel grid.
    /// Each occupied cell represents a single water particle that obeys gravity,
    /// falls diagonally when blocked, and spreads horizontally under pressure.
    /// </summary>
    public class WaterSimulation : ISimulation
    {
        private readonly ParticleGrid<WaterParticle> _grid;
        private readonly bool[] _movedThisFrame;
        private int _frameCount;

        private const int MaxFallDistance = 5;
        private const int MaxSpreadDistance = 4;

        public ParticleGrid<WaterParticle> Grid => _grid;
        public int FlowRate { get; set; } = 10;
        public const int MinFlowRate = 1;
        public const int MaxFlowRate = 50;

        public WaterSimulation(int width, int height)
        {
            _grid = new ParticleGrid<WaterParticle>(width, height);
            _movedThisFrame = new bool[width * height];
        }

        public void Update(float deltaTime)
        {
            _frameCount++;
            Array.Clear(_movedThisFrame);

            bool scanLeftToRight = (_frameCount & 1) == 0;

            // Process bottom-to-top so falling particles settle naturally.
            for (int y = _grid.Height - 1; y >= 0; y--)
            {
                int startX, endX, stepX;
                if (scanLeftToRight)
                { startX = 0; endX = _grid.Width; stepX = 1; }
                else
                { startX = _grid.Width - 1; endX = -1; stepX = -1; }

                for (int x = startX; x != endX; x += stepX)
                {
                    int idx = y * _grid.Width + x;
                    if (!_grid.IsOccupied(x, y) || _movedThisFrame[idx])
                        continue;

                    ProcessParticle(x, y);
                }
            }

            SpawnWater();
        }

        private void ProcessParticle(int x, int y)
        {
            // 1. Try to fall straight down
            int fallTarget = FindFallTarget(x, y);
            if (fallTarget > y)
            {
                MoveParticle(x, y, x, fallTarget);
                return;
            }

            // 2. Try diagonal fall (alternating direction to avoid bias)
            bool leftFirst = ((_frameCount + x + y) & 1) == 0;
            int dx1 = leftFirst ? -1 : 1;
            int dx2 = -dx1;

            if (CanMoveTo(x + dx1, y + 1))
            {
                MoveParticle(x, y, x + dx1, y + 1);
                return;
            }
            if (CanMoveTo(x + dx2, y + 1))
            {
                MoveParticle(x, y, x + dx2, y + 1);
                return;
            }

            // 3. Horizontal spread (simulates pressure equalisation)
            int dir = leftFirst ? -1 : 1;
            int spreadTarget = FindSpreadTarget(x, y, dir);
            if (spreadTarget != x)
            {
                MoveParticle(x, y, spreadTarget, y);
                return;
            }

            spreadTarget = FindSpreadTarget(x, y, -dir);
            if (spreadTarget != x)
            {
                MoveParticle(x, y, spreadTarget, y);
            }
        }

        private int FindFallTarget(int x, int y)
        {
            int target = y;
            for (int d = 1; d <= MaxFallDistance; d++)
            {
                int ny = y + d;
                if (ny >= _grid.Height || _grid.IsOccupied(x, ny))
                    break;
                target = ny;
            }
            return target;
        }

        private int FindSpreadTarget(int x, int y, int direction)
        {
            int target = x;
            for (int d = 1; d <= MaxSpreadDistance; d++)
            {
                int nx = x + direction * d;
                if (!CanMoveTo(nx, y))
                    break;
                target = nx;
            }
            return target;
        }

        private bool CanMoveTo(int x, int y)
        {
            return _grid.InBounds(x, y)
                && !_grid.IsOccupied(x, y)
                && !_movedThisFrame[y * _grid.Width + x];
        }

        private void MoveParticle(int fromX, int fromY, int toX, int toY)
        {
            _grid.Move(fromX, fromY, toX, toY);
            _movedThisFrame[toY * _grid.Width + toX] = true;
        }

        private void SpawnWater()
        {
            int centerX = _grid.Width / 2;
            int spawnWidth = Math.Max(FlowRate / 3, 2);
            int halfWidth = spawnWidth / 2;

            int spawned = 0;
            for (int row = 0; row < 3 && spawned < FlowRate; row++)
            {
                for (int i = -halfWidth; i <= halfWidth && spawned < FlowRate; i++)
                {
                    int x = centerX + i;
                    if (x >= 0 && x < _grid.Width && !_grid.IsOccupied(x, row))
                    {
                        _grid.Set(x, row, WaterParticle.Create());
                        spawned++;
                    }
                }
            }
        }

        public void Reset()
        {
            _grid.ClearAll();
            FlowRate = 10;
        }
    }
}
