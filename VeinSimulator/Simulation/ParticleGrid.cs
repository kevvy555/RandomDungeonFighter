using System;
using System.Runtime.CompilerServices;

namespace VeinSimulator.Simulation
{
    /// <summary>
    /// A fixed-size 2D grid for efficient spatial storage of particles.
    /// Uses flat arrays for cache-friendly access patterns.
    /// </summary>
    public class ParticleGrid<T> where T : struct
    {
        private readonly T[] _cells;
        private readonly bool[] _occupied;

        public int Width { get; }
        public int Height { get; }
        public int Count { get; private set; }

        public ParticleGrid(int width, int height)
        {
            Width = width;
            Height = height;
            _cells = new T[width * height];
            _occupied = new bool[width * height];
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool InBounds(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsOccupied(int x, int y) => _occupied[y * Width + x];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public bool IsOccupiedByIndex(int index) => _occupied[index];

        public ref T GetRef(int x, int y) => ref _cells[y * Width + x];

        public void Set(int x, int y, in T value)
        {
            int idx = y * Width + x;
            if (!_occupied[idx]) Count++;
            _cells[idx] = value;
            _occupied[idx] = true;
        }

        public void Clear(int x, int y)
        {
            int idx = y * Width + x;
            if (_occupied[idx]) Count--;
            _cells[idx] = default;
            _occupied[idx] = false;
        }

        public void Move(int fromX, int fromY, int toX, int toY)
        {
            int fromIdx = fromY * Width + fromX;
            int toIdx = toY * Width + toX;
            _cells[toIdx] = _cells[fromIdx];
            _occupied[toIdx] = true;
            _cells[fromIdx] = default;
            _occupied[fromIdx] = false;
        }

        public void ClearAll()
        {
            Array.Clear(_cells);
            Array.Clear(_occupied);
            Count = 0;
        }
    }
}
