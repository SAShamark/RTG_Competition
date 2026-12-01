using Services.Audio;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossMissile : MonoBehaviour
    {
        [SerializeField] private Renderer _renderer;
        [SerializeField] private ParticleSystem _exhaust;
        [SerializeField] private TrailRenderer _trail;
        [SerializeField] private Gradient _frostTrail = new();
        [SerializeField] private Color _frostExhaust = new(0.45f, 0.85f, 1f);
        [SerializeField] private Material _frostMaterial;
        [SerializeField] private ParticleSystem _smoke;
        [SerializeField, Min(0)] private int _launchPuffs = 6;
        [SerializeField, Min(0.05f)] private float _smokeSpacing = 0.7f;

        [Header("Flight")]
        [SerializeField, Min(0f)] private float _launchSpeed = 12f;
        [SerializeField, Min(0f)] private float _turnSpeed = 16f;
        [SerializeField, Min(0f)] private float _maxSpeed = 36f;
        [SerializeField, Min(0f)] private float _acceleration = 60f;
        [SerializeField, Min(0f)] private float _boostTime = 0.32f;
        [SerializeField, Range(0f, 1f)] private float _launchLift = 0.55f;
        [SerializeField, Min(0f)] private float _turnRate = 120f;
        [SerializeField, Min(0f)] private float _turnGain = 320f;
        [SerializeField, Min(0f)] private float _maxFlightTime = 5f;
        [SerializeField, Min(0f)] private float _hitRadius = 0.3f;
        [SerializeField, Min(1f)] private float _flightScale = 1.7f;
        [SerializeField, Min(0.01f)] private float _growTime = 0.25f;
        [SerializeField] private LayerMask _hitMask = ~0;

        [Header("Sound")]
        [SerializeField] private SoundType _incomingSound = SoundType.BossMissileIncoming;
        [SerializeField, Min(0f)] private float _incomingLead = 0.6f;

        private BossAreaStrike _zone;
        private Vector3 _restScale;
        private Vector3 _position;
        private Vector3 _direction;
        private Vector3 _target;
        private Vector3 _targetNormal;
        private float _speed;
        private float _age;
        private Gradient _fireTrail;
        private ParticleSystem.MinMaxGradient _fireExhaust;
        private Material _fireMaterial;
        private ParticleSystemRenderer _exhaustRenderer;
        private float _sinceSmoke;
        private bool _isHeardIncoming;

        public bool IsFlying => enabled;

        private void Awake()
        {
            _restScale = transform.localScale;
            _fireTrail = _trail.colorGradient;
            _fireExhaust = _exhaust.main.startColor;
            _fireMaterial = _trail.sharedMaterial;
            _exhaustRenderer = _exhaust.GetComponent<ParticleSystemRenderer>();
            _trail.emitting = false;
            enabled = false;
        }

        public void Launch(BossAreaStrike zone, Vector3 target, Vector3 normal, bool isFrost)
        {
            _targetNormal = normal;
            ParticleSystem.MainModule exhaust = _exhaust.main;
            exhaust.startColor = isFrost ? _frostExhaust : _fireExhaust;
            _trail.colorGradient = isFrost ? _frostTrail : _fireTrail;
            _trail.sharedMaterial = isFrost ? _frostMaterial : _fireMaterial;
            _exhaustRenderer.sharedMaterial = _trail.sharedMaterial;
            _zone = zone;
            _target = target;
            _position = transform.position;
            _direction = Vector3.Slerp(transform.forward, Vector3.up, _launchLift).normalized;
            _speed = _launchSpeed;
            _age = 0f;
            _sinceSmoke = 0f;
            _isHeardIncoming = false;
            Puff(_launchPuffs);
            _trail.Clear();
            _trail.emitting = true;
            _exhaust.Play(true);
            enabled = true;
        }

        public void Reload()
        {
            transform.localScale = _restScale;
            _renderer.enabled = true;
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _age += deltaTime;
            Vector3 toTarget = _target - _position;
            float distance = toTarget.magnitude;
            Vector3 wanted = toTarget / Mathf.Max(distance, Mathf.Epsilon);
            float speedLimit = _maxSpeed;
            if (_age > _boostTime)
            {
                float rate = _turnRate + _turnGain * (_age - _boostTime);
                _direction = Vector3.RotateTowards(_direction, wanted, rate * Mathf.Deg2Rad * deltaTime, 0f);
                speedLimit = Mathf.Lerp(_turnSpeed, _maxSpeed, Mathf.Clamp01(Vector3.Dot(_direction, wanted)));
            }

            _speed = Mathf.MoveTowards(_speed, speedLimit, _acceleration * deltaTime);
            if (!_isHeardIncoming && distance <= _speed * _incomingLead)
            {
                _isHeardIncoming = true;
                if (AudioService.Instance != null)
                {
                    AudioService.Instance.PlayAt(_incomingSound, _target);
                }
            }

            float step = _speed * deltaTime;
            if (distance <= step + _hitRadius || _age >= _maxFlightTime)
            {
                Detonate(_target, _targetNormal);
                return;
            }

            if (_age > _boostTime && BossPhysics.Raycast(_position, _direction, step, _hitMask, true, out RaycastHit hit))
            {
                Detonate(hit.point, hit.normal);
                return;
            }

            _position += _direction * step;
            _sinceSmoke += step;
            if (_sinceSmoke >= _smokeSpacing)
            {
                _sinceSmoke = 0f;
                Puff(1);
            }
        }

        private void LateUpdate()
        {
            float grow = Mathf.Clamp01(_age / _growTime);
            transform.SetPositionAndRotation(_position, Quaternion.LookRotation(_direction));
            transform.localScale = _restScale * Mathf.Lerp(1f, _flightScale, grow);
        }

        private void Puff(int count)
        {
            var emit = new ParticleSystem.EmitParams { position = _position, applyShapeToPosition = true };
            _smoke.Emit(emit, count);
        }

        private void Detonate(Vector3 point, Vector3 normal)
        {
            enabled = false;
            _renderer.enabled = false;
            _trail.emitting = false;
            _exhaust.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            _zone.Strike(point, normal);
        }
    }
}
