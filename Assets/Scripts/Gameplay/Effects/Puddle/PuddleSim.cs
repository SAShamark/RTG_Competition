using System;
using UnityEngine;

namespace Gameplay.Effects.Puddle
{
    [Serializable]
    public sealed class PuddleSim
    {
        private enum CellState : byte
        {
            Unknown,
            Open,
            Blocked,
        }

        public const int Channels = 4;

        private const float LitreVolume = 0.001f;
        private const float MaxSpreadShare = 0.2f;
        private const float NeighbourShare = 0.25f;
        private const int MaxStepsPerFrame = 3;
        private const float ReliefSeed = 37.3f;
        private const float StillFlow = 0.000002f;
        private const float StillStir = 0.02f;
        private const float MinStir = 0.001f;
        private const int StepsToRest = 20;
        private const int RestStride = 8;

        [SerializeField, Min(0.02f)] private float _cellSize = 0.1f;
        [SerializeField, Min(0.005f)] private float _stepTime = 0.033f;

        [Header("Pouring")]
        [SerializeField, Min(0.05f)] private float _splashRadius = 0.35f;
        [SerializeField, Min(0.05f)] private float _stirRadius = 1.1f;

        [Header("Spreading")]
        [SerializeField] private float _spreadRate = 6f;
        [SerializeField, Min(0.0001f)] private float _holdDepth = 0.0015f;
        [SerializeField, Min(0.0001f)] private float _fullDepth = 0.006f;

        [Header("Ground relief")]
        [SerializeField] private float _reliefHeight = 0.004f;
        [SerializeField, Min(0.05f)] private float _reliefSize = 1.2f;

        [Header("Drying")]
        [SerializeField] private float _dryRate = 0.00002f;
        [SerializeField] private float _stainFade = 0.01f;
        [SerializeField] private float _calmRate = 1.5f;

        private float[] _ground;
        private float[] _depth;
        private float[] _next;
        private float[] _stain;
        private float[] _stir;
        private CellState[] _states;
        private Func<int, int, bool> _probe;
        private float _debt;
        private int _fromX;
        private int _toX;
        private int _fromY;
        private int _toY;
        private float _flow;
        private int _stillSteps;
        private int _skipped;

        public bool IsResting => !IsWet || _stillSteps >= StepsToRest;

        public int Columns { get; private set; }
        public int Rows { get; private set; }
        public float[] Pixels { get; private set; }
        public bool IsWet { get; private set; }
        public float SplashRadius => _splashRadius;

        public void Init(float width, float length, Func<int, int, bool> probe)
        {
            _probe = probe;
            _debt = 0f;
            IsWet = false;
            Wake();
            int columns = Mathf.CeilToInt(width / _cellSize);
            int rows = Mathf.CeilToInt(length / _cellSize);
            ClearBounds(columns, rows);
            if (_ground != null && columns == Columns && rows == Rows)
            {
                Array.Clear(_depth, 0, _depth.Length);
                Array.Clear(_next, 0, _next.Length);
                Array.Clear(_stain, 0, _stain.Length);
                Array.Clear(_stir, 0, _stir.Length);
                Array.Clear(_states, 0, _states.Length);
                Array.Clear(Pixels, 0, Pixels.Length);
                return;
            }

            Columns = columns;
            Rows = rows;
            int count = Columns * Rows;
            _ground = new float[count];
            _depth = new float[count];
            _next = new float[count];
            _stain = new float[count];
            _stir = new float[count];
            _states = new CellState[count];
            Pixels = new float[count * Channels];
            float frequency = _cellSize / _reliefSize;
            for (int y = 0; y < Rows; y++)
            {
                for (int x = 0; x < Columns; x++)
                {
                    _ground[y * Columns + x] = Mathf.PerlinNoise(x * frequency + ReliefSeed, y * frequency + ReliefSeed) * _reliefHeight;
                }
            }
        }

        public float DepthAt(float u, float v)
        {
            int x = Mathf.Clamp(Mathf.FloorToInt(u * Columns), 0, Columns - 1);
            int y = Mathf.Clamp(Mathf.FloorToInt(v * Rows), 0, Rows - 1);
            return _depth[y * Columns + x];
        }

        public void Pour(float u, float v, float litres)
        {
            float centreX = u * Columns - 0.5f;
            float centreY = v * Rows - 0.5f;
            float splash = _splashRadius / _cellSize;
            float stir = _stirRadius / _cellSize;
            int reach = Mathf.CeilToInt(Mathf.Max(splash, stir));
            // A paraboloid mound of volume V over a disc of radius R peaks at 2V / (πR²).
            float peak = 2f * litres * LitreVolume / (Mathf.PI * _splashRadius * _splashRadius);
            int fromX = Mathf.Max(0, Mathf.FloorToInt(centreX) - reach);
            int toX = Mathf.Min(Columns - 1, Mathf.CeilToInt(centreX) + reach);
            int fromY = Mathf.Max(0, Mathf.FloorToInt(centreY) - reach);
            int toY = Mathf.Min(Rows - 1, Mathf.CeilToInt(centreY) + reach);
            for (int y = fromY; y <= toY; y++)
            {
                for (int x = fromX; x <= toX; x++)
                {
                    float sqr = (x - centreX) * (x - centreX) + (y - centreY) * (y - centreY);
                    int cell = y * Columns + x;
                    float mound = peak * (1f - sqr / (splash * splash));
                    if (mound > 0f && IsOpen(cell))
                    {
                        _depth[cell] += mound;
                    }

                    _stir[cell] = Mathf.Max(_stir[cell], 1f - sqr / (stir * stir));
                }
            }

            Include(fromX, fromY);
            Include(toX, toY);
            Wake();
            IsWet = true;
        }

        public bool Tick(float deltaTime)
        {
            if (!IsWet)
            {
                return false;
            }

            _debt = Mathf.Min(_debt + deltaTime, _stepTime * MaxStepsPerFrame);
            bool hasStepped = false;
            while (_debt >= _stepTime)
            {
                _debt -= _stepTime;
                hasStepped |= Step();
            }

            return hasStepped;
        }

        // Still water changes only by drying and fading, so a settled grid takes one long step in place of several short ones.
        private bool Step()
        {
            if (_stillSteps < StepsToRest)
            {
                _flow = 0f;
                Spread();
                bool isStill = Settle(1) < StillStir && _flow < StillFlow;
                _stillSteps = isStill ? _stillSteps + 1 : 0;
                return true;
            }

            _skipped++;
            if (_skipped < RestStride)
            {
                return false;
            }

            _skipped = 0;
            Settle(RestStride);
            return true;
        }

        private void Wake()
        {
            _stillSteps = 0;
            _skipped = 0;
        }

        private void ClearBounds(int columns, int rows)
        {
            _fromX = columns;
            _toX = -1;
            _fromY = rows;
            _toY = -1;
        }

        private void Include(int x, int y)
        {
            _fromX = Mathf.Min(_fromX, x);
            _toX = Mathf.Max(_toX, x);
            _fromY = Mathf.Min(_fromY, y);
            _toY = Mathf.Max(_toY, y);
        }

        // Water only runs downhill by surface level, and a film thinner than the hold depth clings to the ground and stays put.
        private void Spread()
        {
            float share = Mathf.Min(_spreadRate * _stepTime, MaxSpreadShare);
            Array.Copy(_depth, _next, _depth.Length);
            for (int y = _fromY; y <= _toY; y++)
            {
                for (int x = _fromX; x <= _toX; x++)
                {
                    int cell = y * Columns + x;
                    float limit = (_depth[cell] - _holdDepth) * NeighbourShare;
                    if (limit <= 0f)
                    {
                        continue;
                    }

                    if (x > 0)
                    {
                        Flow(cell, cell - 1, share, limit);
                    }

                    if (x < Columns - 1)
                    {
                        Flow(cell, cell + 1, share, limit);
                    }

                    if (y > 0)
                    {
                        Flow(cell, cell - Columns, share, limit);
                    }

                    if (y < Rows - 1)
                    {
                        Flow(cell, cell + Columns, share, limit);
                    }
                }
            }

            (_depth, _next) = (_next, _depth);
        }

        // Water crosses the shared edge of two neighbouring grids of the same size by the same downhill rule as inside one grid.
        public void Exchange(PuddleSim other, bool isAlongColumns)
        {
            if (other.Columns != Columns || other.Rows != Rows)
            {
                return;
            }

            float share = Mathf.Min(_spreadRate * _stepTime, MaxSpreadShare);
            int count = isAlongColumns ? Rows : Columns;
            for (int i = 0; i < count; i++)
            {
                int mine = isAlongColumns ? i * Columns + Columns - 1 : (Rows - 1) * Columns + i;
                int theirs = isAlongColumns ? i * Columns : i;
                float drop = _ground[mine] + _depth[mine] - other._ground[theirs] - other._depth[theirs];
                PuddleSim source = drop > 0f ? this : other;
                PuddleSim target = drop > 0f ? other : this;
                int from = drop > 0f ? mine : theirs;
                int to = drop > 0f ? theirs : mine;
                float limit = (source._depth[from] - _holdDepth) * NeighbourShare;
                if (limit <= 0f || !target.IsOpen(to))
                {
                    continue;
                }

                float amount = Mathf.Min(Mathf.Abs(drop) * share, limit);
                source._depth[from] -= amount;
                target._depth[to] += amount;
                target.Include(to % Columns, to / Columns);
                target.IsWet = true;
                if (amount >= StillFlow)
                {
                    source.Wake();
                    target.Wake();
                }
            }
        }

        private bool IsOpen(int cell)
        {
            if (_states[cell] == CellState.Unknown)
            {
                _states[cell] = _probe(cell % Columns, cell / Columns) ? CellState.Open : CellState.Blocked;
            }

            return _states[cell] == CellState.Open;
        }

        private void Flow(int from, int to, float share, float limit)
        {
            float drop = _ground[from] + _depth[from] - _ground[to] - _depth[to];
            if (drop <= 0f || !IsOpen(to))
            {
                return;
            }

            float amount = Mathf.Min(drop * share, limit);
            _next[from] -= amount;
            _next[to] += amount;
            if (amount > _flow)
            {
                _flow = amount;
            }
        }

        // Only the box around the cells that hold anything is walked; a flow reaches one cell past it per step.
        private float Settle(int steps)
        {
            float dried = _dryRate * _stepTime * steps;
            float faded = _stainFade * _stepTime * steps;
            float calm = Mathf.Pow(Mathf.Max(0f, 1f - _calmRate * _stepTime), steps);
            float holdScale = 1f / _holdDepth;
            float fullScale = 1f / _fullDepth;
            int fromX = Mathf.Max(0, _fromX - 1);
            int toX = Mathf.Min(Columns - 1, _toX + 1);
            int fromY = Mathf.Max(0, _fromY - 1);
            int toY = Mathf.Min(Rows - 1, _toY + 1);
            float maxStir = 0f;
            ClearBounds(Columns, Rows);
            for (int y = fromY; y <= toY; y++)
            {
                int cell = y * Columns + fromX;
                for (int x = fromX; x <= toX; x++, cell++)
                {
                    float depth = _depth[cell] - dried;
                    if (depth < 0f)
                    {
                        depth = 0f;
                    }

                    float soaked = depth * holdScale;
                    if (soaked > 1f)
                    {
                        soaked = 1f;
                    }

                    float stain = _stain[cell] - faded;
                    if (stain < soaked)
                    {
                        stain = soaked;
                    }

                    float stir = _stir[cell];
                    stir = stir > MinStir ? stir * calm : 0f;
                    _depth[cell] = depth;
                    _stain[cell] = stain;
                    _stir[cell] = stir;
                    int pixel = cell * Channels;
                    Pixels[pixel] = depth * fullScale;
                    Pixels[pixel + 1] = stir;
                    Pixels[pixel + 2] = stain;
                    if (stir > maxStir)
                    {
                        maxStir = stir;
                    }

                    if (stain > 0f || stir > 0f)
                    {
                        if (x < _fromX)
                        {
                            _fromX = x;
                        }

                        if (x > _toX)
                        {
                            _toX = x;
                        }

                        if (y < _fromY)
                        {
                            _fromY = y;
                        }

                        if (y > _toY)
                        {
                            _toY = y;
                        }
                    }
                }
            }

            IsWet = _toX >= _fromX;
            return maxStir;
        }
    }
}
