using Gameplay.Entities.Interactive;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossBlazeFlame : MonoBehaviour
    {
        [SerializeField] private ParticleSystem[] _particles = System.Array.Empty<ParticleSystem>();
        [SerializeField, Range(0f, 1f)] private float _catchIntensity = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _startSize = 0.25f;
        [SerializeField, Range(0f, 1f)] private float _startRate = 0.6f;
        [SerializeField, Min(0.01f)] private float _riseTime = 2.2f;
        [SerializeField, Min(0.01f)] private float _dropTime = 0.8f;

        private float[] _rates;
        private float[] _sizes;
        private float _level;
        private bool _isBurning;

        public FireSource Fire { get; private set; }

        private void Awake()
        {
            _rates = new float[_particles.Length];
            _sizes = new float[_particles.Length];
            for (int i = 0; i < _particles.Length; i++)
            {
                _rates[i] = _particles[i].emission.rateOverTimeMultiplier;
                _sizes[i] = _particles[i].main.startSizeMultiplier;
            }
        }

        public void Catch(FireSource fire)
        {
            Fire = fire;
            _level = 0f;
            transform.SetPositionAndRotation(fire.transform.position, Quaternion.identity);
        }

        public void Drop()
        {
            Fire = null;
            _level = 0f;
            _isBurning = false;
            foreach (ParticleSystem flame in _particles)
            {
                flame.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        // the big flame grows out of its fire: full density from the start, only the size follows the fire,
        // because a few huge sprites popping one by one read as tongues of flame appearing from nowhere
        public void Tick(float deltaTime, float fade)
        {
            float target = Fire == null || Fire.IsOut
                ? 0f
                : Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_catchIntensity, 1f, Fire.Intensity));
            _level = Mathf.MoveTowards(_level, target, deltaTime / (target > _level ? _riseTime : _dropTime));
            float burn = _level * fade;
            SetBurning(burn > 0f);
            if (!_isBurning)
            {
                return;
            }

            float size = Mathf.Lerp(_startSize, 1f, burn);
            float rate = Mathf.Lerp(_startRate, 1f, burn);
            for (int i = 0; i < _particles.Length; i++)
            {
                ParticleSystem.EmissionModule emission = _particles[i].emission;
                emission.rateOverTimeMultiplier = _rates[i] * rate;
                ParticleSystem.MainModule main = _particles[i].main;
                main.startSizeMultiplier = _sizes[i] * size;
            }
        }

        private void SetBurning(bool isBurning)
        {
            if (isBurning == _isBurning)
            {
                return;
            }

            _isBurning = isBurning;
            foreach (ParticleSystem flame in _particles)
            {
                if (isBurning)
                {
                    flame.Play(false);
                }
                else
                {
                    flame.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }
    }
}
