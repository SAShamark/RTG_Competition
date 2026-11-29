using System;
using Services;
using Services.Audio;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossJumpLogic
    {
        private static readonly int JumpId = Animator.StringToHash("Jump");

        [SerializeField, Min(0f)] private float _height = 3.2f;
        [SerializeField, Min(0f)] private float _liftoffTime = 0.467f;
        [SerializeField, Min(0.01f)] private float _touchdownTime = 1.4f;
        [SerializeField, Min(0.01f)] private float _duration = 2f;
        [SerializeField] private SoundType _launchSound = SoundType.BossCockpitClose;
        [SerializeField] private SoundType _landSound = SoundType.BossHeroStomp;

        private Transform _root;
        private Animator _animator;
        private float _time;

        public bool IsActive { get; private set; }
        public float Elevation { get; private set; }

        public void Init(Transform root, Animator animator)
        {
            _root = root;
            _animator = animator;
        }

        public bool TryStart()
        {
            if (IsActive)
            {
                return false;
            }

            IsActive = true;
            _time = 0f;
            _animator.SetTrigger(JumpId);
            return true;
        }

        public void Tick(float deltaTime)
        {
            if (!IsActive)
            {
                return;
            }

            float before = _time;
            _time += deltaTime;
            if (before < _liftoffTime && _time >= _liftoffTime)
            {
                Play(_launchSound);
            }

            if (before < _touchdownTime && _time >= _touchdownTime)
            {
                Play(_landSound);
            }

            // the arc is a parabola through lift-off and touchdown, timed to the Jump clip
            Elevation = _height * Easing.Parabola(Mathf.InverseLerp(_liftoffTime, _touchdownTime, _time));
            IsActive = _time < _duration;
        }

        private void Play(SoundType sound)
        {
            if (AudioService.Instance != null)
            {
                AudioService.Instance.PlayAt(sound, _root.position);
            }
        }
    }
}
