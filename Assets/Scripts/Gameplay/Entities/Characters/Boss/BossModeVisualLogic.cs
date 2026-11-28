using System;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossModeVisualLogic
    {
        private const float FullCircle = Mathf.PI * 2f;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private Renderer[] _renderers;
        [SerializeField] private Light[] _lights;
        [SerializeField, ColorUsage(false, true)] private Color _fireEmission = new(2.4f, 0.34f, 0.02f);
        [SerializeField, ColorUsage(false, true)] private Color _waterEmission = new(0.05f, 0.75f, 2.6f);
        [SerializeField] private Color _fireLight = new(1f, 0.45f, 0.12f);
        [SerializeField] private Color _waterLight = new(0.2f, 0.6f, 1f);
        [SerializeField, Min(0.01f)] private float _switchTime = 0.9f;
        [SerializeField, Range(0f, 1f)] private float _switchDip = 0.85f;
        [SerializeField, Range(0f, 1f)] private float _pulseAmount = 0.12f;
        [SerializeField, Min(0f)] private float _pulseFrequency = 0.7f;
        [SerializeField, Min(0f)] private float _lightIntensity = 6f;
        [SerializeField, Min(0f)] private float _strainBoost = 1.5f;

        private Material _material;
        private Color _fromEmission;
        private Color _toEmission;
        private Color _fromLight;
        private Color _toLight;
        private float _progress = 1f;
        private float _strain;

        public void Init(BossMode mode)
        {
            _material = new Material(_renderers[0].sharedMaterial);
            for (int i = 0; i < _renderers.Length; i++)
            {
                _renderers[i].sharedMaterial = _material;
            }

            _toEmission = _fromEmission = Emission(mode);
            _toLight = _fromLight = LightColor(mode);
            Apply(0f);
        }

        public void Dispose() => UnityEngine.Object.Destroy(_material);

        public void SetMode(BossMode mode)
        {
            float blend = Mathf.SmoothStep(0f, 1f, _progress);
            _fromEmission = Color.Lerp(_fromEmission, _toEmission, blend);
            _fromLight = Color.Lerp(_fromLight, _toLight, blend);
            _toEmission = Emission(mode);
            _toLight = LightColor(mode);
            _progress = 0f;
        }

        public void SetStrain(float strain) => _strain = strain;

        public void Tick(float deltaTime, float time)
        {
            _progress = Mathf.Min(1f, _progress + deltaTime / _switchTime);
            Apply(time);
        }

        private void Apply(float time)
        {
            float blend = Mathf.SmoothStep(0f, 1f, _progress);
            float dip = 1f - _switchDip * Mathf.Sin(_progress * Mathf.PI);
            float pulse = 1f + _pulseAmount * Mathf.Sin(time * _pulseFrequency * FullCircle);
            float level = dip * pulse * (1f + _strain * _strain * _strainBoost);
            _material.SetColor(EmissionId, Color.Lerp(_fromEmission, _toEmission, blend) * level);
            Color lightColor = Color.Lerp(_fromLight, _toLight, blend);
            for (int i = 0; i < _lights.Length; i++)
            {
                _lights[i].color = lightColor;
                _lights[i].intensity = _lightIntensity * level;
            }
        }

        private Color Emission(BossMode mode) => mode == BossMode.Fire ? _fireEmission : _waterEmission;

        private Color LightColor(BossMode mode) => mode == BossMode.Fire ? _fireLight : _waterLight;
    }
}
