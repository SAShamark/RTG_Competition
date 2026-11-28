using System.Collections.Generic;
using Services;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossScorch : MonoBehaviour
    {
        private const int MaxAlive = 36;
        private const int FitProbes = 8;
        private const float FullTurn = 360f;

        private static readonly Vector3[] Axes = { Vector3.down, Vector3.up, Vector3.left, Vector3.right, Vector3.forward, Vector3.back };

        private static readonly List<BossScorch> Alive = new();

        [SerializeField] private DecalProjector _decal;
        [SerializeField] private Light _glow;
        [SerializeField, Min(0.01f)] private float _appearTime = 0.25f;
        [SerializeField, Min(0.01f)] private float _glowTime = 7f;
        [SerializeField, Min(0f)] private float _lifetime = 90f;
        [SerializeField, Min(0.01f)] private float _fadeTime = 10f;

        [Header("Surface")]
        [SerializeField] private LayerMask _mask = ~0;
        [SerializeField, Min(0f)] private float _reach = 1.6f;
        [SerializeField, Min(0f)] private float _lift = 0.45f;
        [SerializeField, Min(0f)] private float _fitLift = 0.25f;
        [SerializeField, Range(0.1f, 1f)] private float _minFit = 0.35f;

        private float _glowIntensity;
        private Vector3 _size;
        private float _age;

        private void Awake()
        {
            _glowIntensity = _glow.intensity;
            _size = _decal.size;
        }

        private void OnEnable()
        {
            _age = 0f;
            _decal.fadeFactor = 0f;
            Conform();
            Alive.Add(this);
            if (Alive.Count > MaxAlive)
            {
                Alive[0].Expire();
            }
        }

        private void OnDisable() => Alive.Remove(this);

        private void Update()
        {
            _age += Time.deltaTime;
            float glow = 1f - Mathf.Clamp01(_age / _glowTime);
            _glow.intensity = _glowIntensity * glow * glow;
            _glow.enabled = glow > 0f;
            _decal.fadeFactor = Mathf.Min(Mathf.Clamp01(_age / _appearTime), Mathf.Clamp01((_lifetime - _age) / _fadeTime));
            if (_age >= _lifetime)
            {
                PrefabPool.Release(gameObject);
            }
        }

        // the mark turns to face the surface it really lies on and shrinks to stay clear of the walls around it,
        // otherwise the projection smears down every wall that stands inside its box
        private void Conform()
        {
            Vector3 origin = transform.position;
            if (!BossPhysics.Raycast(origin, transform.forward, _reach, _mask, true, out RaycastHit surface) && !TryNearest(origin, out surface))
            {
                _decal.size = _size;
                return;
            }

            Vector3 normal = surface.normal;
            Quaternion facing = Quaternion.LookRotation(-normal);
            transform.SetPositionAndRotation(surface.point + normal * _lift, facing);

            float half = Mathf.Max(_size.x, _size.y) * 0.5f;
            float free = half;
            Vector3 centre = surface.point + normal * _fitLift;
            for (int i = 0; i < FitProbes; i++)
            {
                Vector3 direction = facing * (Quaternion.Euler(0f, 0f, FullTurn * i / FitProbes) * Vector3.right);
                if (BossPhysics.Raycast(centre, direction, half, _mask, true, out RaycastHit wall))
                {
                    free = Mathf.Min(free, wall.distance);
                }
            }

            float fit = Mathf.Max(_minFit, free / half);
            _decal.size = new Vector3(_size.x * fit, _size.y * fit, _size.z);
        }

        private bool TryNearest(Vector3 origin, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            foreach (Vector3 axis in Axes)
            {
                if (BossPhysics.Raycast(origin, axis, _reach, _mask, true, out RaycastHit hit) && hit.distance < best)
                {
                    best = hit.distance;
                    nearest = hit;
                }
            }

            return best < float.MaxValue;
        }

        private void Expire() => _age = Mathf.Max(_age, _lifetime - _fadeTime);
    }
}
