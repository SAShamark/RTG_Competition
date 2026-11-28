using System;
using Gameplay.Entities.Characters.Boss;
using Services.Audio;
using Unity.Cinemachine;
using UnityEngine;

namespace Gameplay.Cinematics
{
    [Serializable]
    public sealed class BossHeroStep
    {
        private enum Phase
        {
            Waiting = 0,
            Falling = 1,
            Impact = 2,
            Recover = 3,
            Done = 4,
        }

        [SerializeField] private Transform _line;
        [SerializeField] private ParticleSystem[] _bursts = Array.Empty<ParticleSystem>();
        [SerializeField] private CinemachineImpulseSource _impulse;
        [SerializeField, Range(0.02f, 1f)] private float _timeScale = 0.16f;
        [SerializeField, Min(0f)] private float _triggerHeight = 0.5f;
        [SerializeField, Min(0.01f)] private float _easeInTime = 0.2f;
        [SerializeField, Min(0f)] private float _impactHold = 1.1f;
        [SerializeField, Min(0.01f)] private float _recoverTime = 0.9f;
        [SerializeField, Min(0f)] private float _timeout = 4f;
        [SerializeField, Min(0f)] private float _impulseForce = 0.9f;
        [SerializeField, Min(0f)] private float _prewarmDepth = 1.5f;
        [SerializeField] private SoundType _slowMoSound = SoundType.BossSlowMo;
        [SerializeField] private SoundType _impactSound = SoundType.BossHeroStomp;

        private BossLegIkLogic _legs;
        private Phase _phase;
        private int _leg;
        private float _timer;
        private float _fixedDeltaTime;
        private float[] _lastLift;

        public float Slowness { get; private set; }

        public void Begin(BossMechControl boss)
        {
            _legs = boss.Legs;
            _legs.FootPlanted += HandleFootPlanted;
            _phase = Phase.Waiting;
            _timer = 0f;
            _fixedDeltaTime = Time.fixedDeltaTime;
            _lastLift = new float[_legs.Count];
            Slowness = 0f;
            Prewarm();
        }

        public void End()
        {
            _legs.FootPlanted -= HandleFootPlanted;
            _phase = Phase.Done;
            Slowness = 0f;
            Apply();
        }

        public void Tick()
        {
            float deltaTime = Time.unscaledDeltaTime;
            switch (_phase)
            {
                case Phase.Waiting:
                    Watch();
                    break;
                case Phase.Falling:
                    Slowness = Mathf.MoveTowards(Slowness, 1f, deltaTime / _easeInTime);
                    Advance(deltaTime, _timeout, Phase.Recover);
                    break;
                case Phase.Impact:
                    Advance(deltaTime, _impactHold, Phase.Recover);
                    break;
                case Phase.Recover:
                    Slowness = Mathf.MoveTowards(Slowness, 0f, deltaTime / _recoverTime);
                    if (Slowness <= 0f)
                    {
                        _phase = Phase.Done;
                    }

                    break;
            }

            Apply();
        }

        // one hidden play under the ground compiles the effect shaders before the slow-motion beat
        private void Prewarm()
        {
            foreach (ParticleSystem burst in _bursts)
            {
                burst.transform.position = _line.position + Vector3.down * _prewarmDepth;
                burst.Play(true);
            }
        }

        private void Watch()
        {
            for (int i = 0; i < _legs.Count; i++)
            {
                float lift = _legs.FootLift(i);
                bool isFalling = lift < _lastLift[i];
                _lastLift[i] = lift;
                if (_legs.IsPlanted(i) || !isFalling || lift > _triggerHeight || !IsBeyondLine(_legs.FootTarget(i)))
                {
                    continue;
                }

                _leg = i;
                _phase = Phase.Falling;
                _timer = 0f;
                Play(_slowMoSound, _legs.FootTarget(i));
                return;
            }
        }

        private void Advance(float deltaTime, float duration, Phase next)
        {
            _timer += deltaTime;
            if (_timer >= duration)
            {
                _phase = next;
                _timer = 0f;
            }
        }

        private void HandleFootPlanted(int leg, Vector3 point, Vector3 normal)
        {
            bool isHero = _phase == Phase.Falling && leg == _leg;
            bool isMissed = _phase == Phase.Waiting && IsBeyondLine(point);
            if (!isHero && !isMissed)
            {
                return;
            }

            _phase = Phase.Impact;
            _timer = 0f;
            Slowness = 1f;
            Apply();
            foreach (ParticleSystem burst in _bursts)
            {
                burst.transform.position = point;
                burst.Play(true);
            }

            _impulse.GenerateImpulseAt(point, Vector3.down * _impulseForce);
            Play(_impactSound, point);
        }

        private bool IsBeyondLine(Vector3 point)
        {
            Vector3 offset = point - _line.position;
            return Vector3.Dot(offset, _line.forward) > 0f && Vector3.Dot(offset, _line.right) < 0f;
        }

        private void Apply()
        {
            float scale = Mathf.Lerp(1f, _timeScale, Slowness);
            Time.timeScale = scale;
            Time.fixedDeltaTime = _fixedDeltaTime * scale;
        }

        private static void Play(SoundType sound, Vector3 point)
        {
            if (AudioService.Instance != null)
            {
                AudioService.Instance.PlayAt(sound, point);
            }
        }
    }
}
