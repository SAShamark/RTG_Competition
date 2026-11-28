using System.Collections.Generic;
using Gameplay.Entities.Interactive;
using Services;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossProjectile : MonoBehaviour
    {
        private const int MaxPushed = 24;
        private const float Instant = 1f;
        private const float MinSpeedSqr = 0.01f;

        private static readonly Collider[] Pushed = new Collider[MaxPushed];

        [SerializeField] private BossMode _mode;
        [SerializeField] private Transform _model;
        [SerializeField, Min(0f)] private float _radius = 0.3f;
        [SerializeField, Min(0f)] private float _gravityScale = 0.35f;
        [SerializeField, Min(0f)] private float _lifetime = 6f;
        [SerializeField, Min(0f)] private float _spin = 360f;
        [SerializeField] private LayerMask _hitMask = ~0;

        [Header("Impact")]
        [SerializeField, Min(0f)] private float _blastRadius = 3f;
        [SerializeField, Min(0f)] private float _firePower = 0.5f;
        [SerializeField, Min(0f)] private float _pushForce = 4f;
        [SerializeField, Min(0f)] private float _pushLift = 0.3f;
        [SerializeField] private GameObject _impactEffect;
        [SerializeField, Min(0f)] private float _effectOffset = 0.15f;
        [SerializeField] private Vector3 _effectAxis = Vector3.forward;

        private Vector3 _velocity;
        private float _age;
        private float _roll;

        public float GravityScale => _gravityScale;

        private void OnEnable()
        {
            _age = 0f;
            _roll = 0f;
        }

        public void Launch(Vector3 velocity)
        {
            _velocity = velocity;
            _model.rotation = Quaternion.LookRotation(velocity);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _age += deltaTime;
            if (_age > _lifetime)
            {
                PrefabPool.Release(gameObject);
                return;
            }

            _velocity += Physics.gravity * (_gravityScale * deltaTime);
            Vector3 step = _velocity * deltaTime;
            if (BossPhysics.SphereCast(transform.position, _radius, step.normalized, step.magnitude, _hitMask, false, out RaycastHit hit))
            {
                Impact(hit.point, hit.normal);
                return;
            }

            transform.position += step;
            if (_velocity.sqrMagnitude > MinSpeedSqr)
            {
                _roll += _spin * deltaTime;
                _model.rotation = Quaternion.LookRotation(_velocity) * Quaternion.Euler(0f, 0f, _roll);
            }
        }

        private void Impact(Vector3 point, Vector3 normal)
        {
            AffectFires(point);
            Push(point);
            if (_impactEffect != null)
            {
                PrefabPool.Take(_impactEffect, point + normal * _effectOffset, Quaternion.FromToRotation(_effectAxis, normal));
            }

            PrefabPool.Release(gameObject);
        }

        private void AffectFires(Vector3 point)
        {
            IReadOnlyList<FireSource> fires = FireSource.Active;
            float reach = _blastRadius * _blastRadius;
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                FireSource fire = fires[i];
                if ((fire.transform.position - point).sqrMagnitude > reach)
                {
                    continue;
                }

                if (_mode == BossMode.Fire)
                {
                    fire.Grow(_firePower);
                }
                else
                {
                    fire.Douse(_firePower, Instant);
                }
            }
        }

        private void Push(Vector3 point)
        {
            int count = Physics.OverlapSphereNonAlloc(point, _blastRadius, Pushed, _hitMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Rigidbody body = Pushed[i].attachedRigidbody;
                if (body != null && !body.isKinematic)
                {
                    body.AddExplosionForce(_pushForce, point, _blastRadius, _pushLift, ForceMode.Impulse);
                }
            }
        }
    }
}
