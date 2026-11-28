using System;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossThermalGauge
    {
        [SerializeField, Min(0f)] private float _coolRate = 0.22f;
        [SerializeField, Min(0f)] private float _coolDelay = 0.6f;
        [SerializeField, Range(0f, 1f)] private float _resumeLevel = 0.3f;
        [SerializeField] private ParticleSystem[] _vents = Array.Empty<ParticleSystem>();

        private float _sinceLoad;

        public float Level { get; private set; }
        public bool IsLocked { get; private set; }

        public bool Load(float amount)
        {
            _sinceLoad = 0f;
            Level = Mathf.Min(1f, Level + amount);
            if (Level < 1f || IsLocked)
            {
                return false;
            }

            IsLocked = true;
            foreach (ParticleSystem vent in _vents)
            {
                vent.Play(true);
            }

            return true;
        }

        public void Tick(float deltaTime)
        {
            _sinceLoad += deltaTime;
            if (IsLocked || _sinceLoad >= _coolDelay)
            {
                Level = Mathf.Max(0f, Level - _coolRate * deltaTime);
            }

            if (IsLocked && Level <= _resumeLevel)
            {
                IsLocked = false;
            }
        }
    }

    [Serializable]
    public sealed class BossThermalLogic
    {
        private const float FullCircle = Mathf.PI * 2f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");

        [SerializeField, Range(0f, 1f)] private float _heatPerShot = 0.09f;
        [SerializeField, Min(0f)] private float _chillPerSecond = 0.12f;
        [SerializeField] private BossThermalGauge _heat = new();
        [SerializeField] private BossThermalGauge _chill = new();

        [Header("Barrels")]
        [SerializeField] private Renderer[] _barrels = Array.Empty<Renderer>();
        [SerializeField, ColorUsage(false, true)] private Color _hotGlow = new(5f, 0.9f, 0.12f);
        [SerializeField, ColorUsage(false, true)] private Color _frostGlow = new(0.7f, 1.9f, 3.4f);
        [SerializeField, Min(0.1f)] private float _glowPower = 1.4f;
        [SerializeField, Range(0f, 1f)] private float _lockedFlicker = 0.3f;
        [SerializeField, Min(0f)] private float _flickerFrequency = 7f;

        private MaterialPropertyBlock _block;
        private bool _isGlowing;

        public event Action Locked;

        public bool IsLocked(BossMode mode) => Gauge(mode).IsLocked;

        public float Level(BossMode mode) => Gauge(mode).Level;

        public void AddShot() => Report(_heat.Load(_heatPerShot));

        public void AddSpray(float deltaTime) => Report(_chill.Load(_chillPerSecond * deltaTime));

        public void Tick(float deltaTime, float time)
        {
            _heat.Tick(deltaTime);
            _chill.Tick(deltaTime);
            Glow(time);
        }

        // hot barrels glow by themselves: the block swaps the emission mask for a plain white one over the whole barrel
        private void Glow(float time)
        {
            bool isGlowing = _heat.Level > 0f || _chill.Level > 0f;
            if (!isGlowing && !_isGlowing)
            {
                return;
            }

            _isGlowing = isGlowing;
            _block ??= new MaterialPropertyBlock();
            if (isGlowing)
            {
                float flicker = 1f + _lockedFlicker * Mathf.Sin(time * _flickerFrequency * FullCircle);
                Color glow = _hotGlow * (Strength(_heat) * (_heat.IsLocked ? flicker : 1f))
                    + _frostGlow * (Strength(_chill) * (_chill.IsLocked ? flicker : 1f));
                _block.SetTexture(EmissionMapId, Texture2D.whiteTexture);
                _block.SetColor(EmissionId, glow);
            }

            foreach (Renderer barrel in _barrels)
            {
                barrel.SetPropertyBlock(isGlowing ? _block : null);
            }
        }

        private float Strength(BossThermalGauge gauge) => Mathf.Pow(gauge.Level, _glowPower);

        private BossThermalGauge Gauge(BossMode mode) => mode == BossMode.Fire ? _heat : _chill;

        private void Report(bool hasLocked)
        {
            if (hasLocked)
            {
                Locked?.Invoke();
            }
        }
    }
}
