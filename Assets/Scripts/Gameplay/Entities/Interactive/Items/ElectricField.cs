using System.Collections.Generic;
using Gameplay.Effects.Puddle;
using Services.Audio;
using UnityEngine;

namespace Gameplay.Entities.Interactive.Items
{
    public sealed class ElectricField : MonoBehaviour
    {
        private static readonly List<ElectricField> Fields = new();

        [SerializeField, Min(0f)] private float _radius = 3.5f;
        [SerializeField, Min(0.05f)] private float _probeSpacing = 0.3f;
        [SerializeField, Min(0f)] private float _minDepth = 0.0008f;
        [SerializeField, Min(0f)] private float _dropHeight = 3f;
        [SerializeField] private LayerMask _floorMask = ~0;
        [SerializeField, Min(0f)] private float _duration = 8f;
        [SerializeField, Min(0f)] private float _dryLifetime = 1.5f;

        [Header("Shock")]
        [SerializeField, Range(0f, 1f)] private float _shock = 1f;
        [SerializeField, Min(0f)] private float _contactRadius = 0.45f;
        [SerializeField, Min(0f)] private float _contactHeight = 2.2f;

        [Header("Visuals")]
        [SerializeField] private ParticleSystem _arcs;
        [SerializeField, Min(0f)] private float _arcRate = 22f;
        [SerializeField, Min(0f)] private float _arcLift = 0.35f;
        [SerializeField] private ParticleSystem _sparks;
        [SerializeField, Min(0f)] private float _sparkRate = 60f;
        [SerializeField, Min(0f)] private float _sparkLift = 0.04f;
        [SerializeField] private Vector2 _sparkSpeed = new(0.4f, 1.6f);
        [SerializeField] private Light _glow;
        [SerializeField, Min(0f)] private float _glowLift = 0.4f;
        [SerializeField, Min(0f)] private float _flickerSpeed = 22f;
        [SerializeField, Range(0f, 1f)] private float _flickerAmount = 0.6f;

        [Header("Sound")]
        [SerializeField] private SoundType _hum = SoundType.ElectricHum;

        private readonly List<Vector3> _wet = new();
        private ISoundLoop _loop = SilentLoop.Instance;
        private float _lifetime;
        private float _glowPeak;
        private float _arcDebt;
        private float _sparkDebt;
        private float _time;

        private bool IsLive => _wet.Count > 0 && _time < _lifetime;

        public static float ShockAt(Vector3 position)
        {
            float shock = 0f;
            foreach (ElectricField field in Fields)
            {
                if (field.Covers(position))
                {
                    shock = Mathf.Max(shock, field._shock);
                }
            }

            return shock;
        }

        private void OnEnable() => Fields.Add(this);

        private void OnDisable() => Fields.Remove(this);

        private void Start()
        {
            Vector3 center = transform.position;
            if (GroundProbe.TryFind(center, _dropHeight, _floorMask, out RaycastHit floor))
            {
                center = floor.point;
            }

            Scan(center);
            _glowPeak = _glow.intensity;
            _glow.transform.position = center + Vector3.up * _glowLift;
            _glow.enabled = _wet.Count > 0;
            _lifetime = _wet.Count > 0 ? _duration : _dryLifetime;
            if (_wet.Count > 0)
            {
                _loop = AudioService.Instance.PlayLoop(_hum, transform);
            }
        }

        private void Update()
        {
            _time += Time.deltaTime;
            if (_time >= _lifetime)
            {
                _loop.Stop();
                Destroy(gameObject);
                return;
            }

            if (_wet.Count == 0)
            {
                return;
            }

            Emit(_arcs, ref _arcDebt, _arcRate, _arcLift, Vector2.zero, Time.deltaTime);
            Emit(_sparks, ref _sparkDebt, _sparkRate, _sparkLift, _sparkSpeed, Time.deltaTime);
            _glow.intensity = _glowPeak * (1f - _flickerAmount * Mathf.PerlinNoise(_time * _flickerSpeed, 0f));
        }

        // The charge lives only where the puddle really holds water, so the field takes the shape of the puddle it hit.
        private void Scan(Vector3 center)
        {
            int steps = Mathf.CeilToInt(_radius / _probeSpacing);
            for (int z = -steps; z <= steps; z++)
            {
                for (int x = -steps; x <= steps; x++)
                {
                    var offset = new Vector3(x * _probeSpacing, 0f, z * _probeSpacing);
                    Vector3 point = center + offset;
                    if (offset.sqrMagnitude <= _radius * _radius && PuddleControl.DepthAt(point) >= _minDepth)
                    {
                        _wet.Add(point);
                    }
                }
            }
        }

        private void Emit(ParticleSystem system, ref float debt, float rate, float lift, Vector2 speed, float deltaTime)
        {
            var burst = new ParticleSystem.EmitParams { applyShapeToPosition = false };
            debt += rate * deltaTime;
            while (debt >= 1f)
            {
                debt -= 1f;
                Vector2 jitter = Random.insideUnitCircle * _probeSpacing;
                burst.position = _wet[Random.Range(0, _wet.Count)] + new Vector3(jitter.x, lift, jitter.y);
                burst.velocity = (Random.insideUnitSphere + Vector3.up).normalized * Random.Range(speed.x, speed.y);
                system.Emit(burst, 1);
            }
        }

        private bool Covers(Vector3 position)
        {
            if (!IsLive)
            {
                return false;
            }

            float reach = _contactRadius * _contactRadius;
            foreach (Vector3 point in _wet)
            {
                Vector3 offset = position - point;
                float height = offset.y;
                offset.y = 0f;
                if (height >= 0f && height <= _contactHeight && offset.sqrMagnitude <= reach)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
