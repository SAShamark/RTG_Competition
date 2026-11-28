using System;
using Unity.Cinemachine;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossTransformLogic
    {
        private static readonly int WaterId = Animator.StringToHash("Water");

        [SerializeField] private ParticleSystem[] _waterVents;
        [SerializeField] private ParticleSystem[] _fireVents;
        [SerializeField] private CinemachineImpulseSource _impulse;
        [SerializeField, Min(0f)] private float _impulseForce = 0.35f;

        private Transform _root;
        private Animator _animator;

        public void Init(Transform root, Animator animator, BossMode mode)
        {
            _root = root;
            _animator = animator;
            _animator.SetBool(WaterId, mode == BossMode.Water);
        }

        public void Play(BossMode mode)
        {
            _animator.SetBool(WaterId, mode == BossMode.Water);
            foreach (ParticleSystem vent in mode == BossMode.Water ? _waterVents : _fireVents)
            {
                vent.Play(true);
            }

            _impulse.GenerateImpulseAt(_root.position, Vector3.down * _impulseForce);
        }
    }
}
