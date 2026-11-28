using System;
using Services;
using Unity.Cinemachine;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossShotSet
    {
        [SerializeField] private BossProjectile _projectile;
        [SerializeField] private ParticleSystem[] _flashes;
        [SerializeField, Min(0.05f)] private float _interval = 0.7f;
        [SerializeField, Min(0.1f)] private float _speed = 26f;

        public BossProjectile Projectile => _projectile;
        public float Interval => _interval;
        public float Speed => _speed;

        public void PlayFlash(int gun) => _flashes[gun].Play(true);
    }

    [Serializable]
    public sealed class BossWeaponLogic
    {
        private static readonly int[] FireIds = { Animator.StringToHash("FireL"), Animator.StringToHash("FireR") };

        [SerializeField] private Transform[] _guns;
        [SerializeField] private Transform[] _muzzles;
        [SerializeField] private BossShotSet _fire = new();
        [SerializeField] private BossShotSet _water = new();
        [SerializeField, Range(0f, 60f)] private float _maxAim = 22f;
        [SerializeField, Min(0f)] private float _aimSpeed = 50f;
        [SerializeField, Min(0.1f)] private float _minLobTime = 0.55f;
        [SerializeField, Min(0.1f)] private float _maxLobTime = 1.8f;
        [SerializeField, Min(0f)] private float _defaultRange = 30f;
        [SerializeField] private CinemachineImpulseSource _recoilImpulse;
        [SerializeField, Min(0f)] private float _recoilForce = 0.7f;

        private Transform _root;
        private Animator _animator;
        private Quaternion[] _aim;
        private Vector3 _target;
        private bool _hasTarget;
        private float _cooldown;
        private int _next;

        public bool IsReady => _cooldown <= 0f;

        public Vector3 MuzzlePosition(int gun) => _muzzles[gun].position;

        public void Init(Transform root, Animator animator)
        {
            _root = root;
            _animator = animator;
            _aim = new Quaternion[_guns.Length];
            for (int i = 0; i < _aim.Length; i++)
            {
                _aim[i] = Quaternion.identity;
            }
        }

        public void SetTarget(Vector3 point)
        {
            _target = point;
            _hasTarget = true;
        }

        public void ClearTarget() => _hasTarget = false;

        public void Tick(float deltaTime) => _cooldown = Mathf.Max(0f, _cooldown - deltaTime);

        public int Fire(BossMode mode)
        {
            BossShotSet shots = Shots(mode);
            int gun = _next;
            _next = (_next + 1) % _guns.Length;
            _cooldown = shots.Interval;

            Transform muzzle = _muzzles[gun];
            Vector3 target = _hasTarget ? _target : muzzle.position + muzzle.forward * _defaultRange;
            Vector3 velocity = Lob(shots, muzzle.position, target);
            BossProjectile projectile = PrefabPool.Take(shots.Projectile, muzzle.position, Quaternion.LookRotation(velocity));
            projectile.Launch(velocity);

            shots.PlayFlash(gun);
            _recoilImpulse.GenerateImpulseAt(muzzle.position, -muzzle.forward * _recoilForce);
            _animator.SetTrigger(FireIds[gun]);
            return gun;
        }

        public void LateTick(float deltaTime, BossMode mode)
        {
            BossShotSet shots = Shots(mode);
            Quaternion rootRotation = _root.rotation;
            Quaternion toLocal = Quaternion.Inverse(rootRotation);
            for (int i = 0; i < _guns.Length; i++)
            {
                Quaternion wanted = Quaternion.identity;
                if (_hasTarget)
                {
                    Transform muzzle = _muzzles[i];
                    Quaternion turn = Quaternion.FromToRotation(muzzle.forward, Lob(shots, muzzle.position, _target));
                    wanted = toLocal * Quaternion.RotateTowards(Quaternion.identity, turn, _maxAim) * rootRotation;
                }

                _aim[i] = Quaternion.RotateTowards(_aim[i], wanted, _aimSpeed * deltaTime);
                _guns[i].rotation = rootRotation * _aim[i] * toLocal * _guns[i].rotation;
            }
        }

        private BossShotSet Shots(BossMode mode) => mode == BossMode.Fire ? _fire : _water;

        // launch velocity of the arc that reaches the target in a flight time proportional to the distance
        private Vector3 Lob(BossShotSet shots, Vector3 from, Vector3 to)
        {
            Vector3 offset = to - from;
            float time = Mathf.Clamp(offset.magnitude / shots.Speed, _minLobTime, _maxLobTime);
            Vector3 velocity = offset / time;
            velocity.y -= 0.5f * Physics.gravity.y * shots.Projectile.GravityScale * time;
            return velocity;
        }
    }
}
