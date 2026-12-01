using System;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossFeelerRing
    {
        [SerializeField, Min(0f)] private float _height = 2.4f;
        [SerializeField, Min(0f)] private float _footprintRadius = 2.7f;
        [SerializeField, Min(0.01f)] private float _probeRadius = 0.8f;
        [SerializeField, Min(0f)] private float _minObstacleSize;

        public float Height => _height;
        public float ProbeRadius => _probeRadius;
        public float Reach => _footprintRadius - _probeRadius;

        public bool Blocks(Collider obstacle)
        {
            Vector3 size = obstacle.bounds.size;
            return Mathf.Max(size.x, size.z) >= _minObstacleSize;
        }
    }

    [Serializable]
    public sealed class BossLocomotionLogic
    {
        private const float MinInput = 0.0001f;
        private const float FullTurn = 360f;

        private static readonly int MovingId = Animator.StringToHash("Moving");
        private static readonly int WalkSpeedId = Animator.StringToHash("WalkSpeed");
        private static readonly int StrideId = Animator.StringToHash("Stride");

        [Header("Movement")]
        [SerializeField, Min(0f)] private float _moveSpeed = 1.3f;
        [SerializeField, Range(0f, 1f)] private float _strafeFactor = 0.8f;
        [SerializeField, Range(0f, 1f)] private float _backwardFactor = 0.7f;
        [SerializeField, Min(0f)] private float _acceleration = 2.6f;
        [SerializeField, Min(0f)] private float _turnSpeed = 90f;
        [SerializeField, Range(1f, 180f)] private float _moveCone = 75f;

        [Header("Walk cycle")]
        [SerializeField, Min(0.01f)] private float _clipSpeed = 1.075f;
        [SerializeField, Min(0.01f)] private float _clipTurnRate = 50f;
        [SerializeField, Min(1f)] private float _maxCycleSpeed = 2f;
        [SerializeField, Min(0f)] private float _stanceTime = 1.1f;
        [SerializeField, Min(0f)] private float _movingThreshold = 0.05f;
        [SerializeField, Min(0f)] private float _turningThreshold = 2f;
        [SerializeField, Min(0.01f)] private float _stepTurnSmoothTime = 0.2f;

        [Header("Ground")]
        [SerializeField, Min(0.01f)] private float _heightSmoothTime = 0.3f;
        [SerializeField, Range(0f, 1f)] private float _tiltWeight = 0.6f;
        [SerializeField, Range(0f, 45f)] private float _maxTilt = 12f;
        [SerializeField, Min(0f)] private float _tiltSpeed = 15f;

        [Header("Obstacles")]
        [SerializeField] private LayerMask _obstacleMask = ~0;
        [SerializeField] private BossFeelerRing[] _rings = Array.Empty<BossFeelerRing>();
        [SerializeField, Min(3)] private int _probeCount = 12;
        [SerializeField, Min(0f)] private float _skin = 0.25f;
        [SerializeField, Min(0f)] private float _pushOutSpeed = 1.5f;
        [SerializeField, Range(0f, 1f)] private float _blockedShare = 0.15f;

        private Transform _root;
        private Animator _animator;
        private BossLegIkLogic _legs;
        private Vector3 _input;
        private Vector3 _facing;
        private Vector3 _velocity;
        private float _yaw;
        private float _groundHeight;
        private float _heightVelocity;
        private float _stepTurnRate;
        private float _stepTurnVelocity;
        private Quaternion _tilt = Quaternion.identity;

        public bool IsLocked { get; set; }
        public bool IgnoresObstacles { get; set; }
        public bool IsStrafing { get; set; }
        public float Speed { get; private set; }
        public bool IsMoving => Speed > _movingThreshold;
        public bool IsBlocked { get; private set; }
        public float Elevation { get; set; }

        public void Init(Transform root, Animator animator, BossLegIkLogic legs)
        {
            _root = root;
            _animator = animator;
            _legs = legs;
            _yaw = root.eulerAngles.y;
            _groundHeight = root.position.y;
        }

        public void SetInput(Vector3 direction)
        {
            direction.y = 0f;
            _input = Vector3.ClampMagnitude(direction, 1f);
        }

        public void SetFacing(Vector3 direction)
        {
            direction.y = 0f;
            _facing = direction;
        }

        public float FacingError(Vector3 direction) => Mathf.Abs(Mathf.DeltaAngle(_yaw, Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg));

        public void Warp(Vector3 position, Quaternion rotation)
        {
            _yaw = rotation.eulerAngles.y;
            _tilt = Quaternion.identity;
            _groundHeight = position.y;
            _heightVelocity = 0f;
            _velocity = Vector3.zero;
            _stepTurnRate = 0f;
            _stepTurnVelocity = 0f;
            Speed = 0f;
            _root.SetPositionAndRotation(position, Quaternion.Euler(0f, _yaw, 0f));
            _legs.Reset();
        }

        public void Tick(float deltaTime)
        {
            Vector3 input = IsLocked ? Vector3.zero : _input;
            bool hasInput = input.sqrMagnitude > MinInput;
            bool hasFacing = !IsLocked && _facing.sqrMagnitude > MinInput;
            Vector3 heading = IsStrafing && hasFacing || !hasInput ? (hasFacing ? _facing : Vector3.zero) : input;

            float turn = 0f;
            float misalignment = 0f;
            if (heading.sqrMagnitude > MinInput)
            {
                float delta = Mathf.DeltaAngle(_yaw, Mathf.Atan2(heading.x, heading.z) * Mathf.Rad2Deg);
                turn = Mathf.Clamp(delta, -_turnSpeed * deltaTime, _turnSpeed * deltaTime);
                _yaw += turn;
                misalignment = Mathf.Abs(delta);
            }

            Quaternion yawRotation = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 forward = yawRotation * Vector3.forward;
            Vector3 wanted = Vector3.zero;
            if (hasInput)
            {
                wanted = IsStrafing
                    ? input * (_moveSpeed * DirectionFactor(Vector3.Dot(input.normalized, forward)))
                    : forward * (_moveSpeed * input.magnitude * Mathf.InverseLerp(_moveCone, 0f, misalignment));
            }

            Vector3 pushOut = Vector3.zero;
            IsBlocked = false;
            if (!IgnoresObstacles)
            {
                float asked = wanted.magnitude;
                wanted = Avoid(wanted, out pushOut);
                IsBlocked = asked * asked > MinInput && wanted.magnitude < asked * _blockedShare;
            }

            _velocity = Vector3.MoveTowards(_velocity, wanted, _acceleration * deltaTime);
            Speed = _velocity.magnitude;
            Vector3 position = _root.position + _velocity * deltaTime + Vector3.ClampMagnitude(pushOut, _pushOutSpeed * deltaTime);
            _legs.GetGround(out float height, out Vector3 normal);
            _groundHeight = Mathf.SmoothDamp(_groundHeight, height, ref _heightVelocity, _heightSmoothTime, Mathf.Infinity, deltaTime);
            position.y = _groundHeight + Elevation;

            Quaternion slope = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, normal), _maxTilt);
            Quaternion wantedTilt = Quaternion.Slerp(Quaternion.identity, slope, _tiltWeight);
            _tilt = Quaternion.RotateTowards(_tilt, wantedTilt, _tiltSpeed * deltaTime);
            _root.SetPositionAndRotation(position, _tilt * yawRotation);

            float turnRate = deltaTime > 0f ? turn / deltaTime : 0f;
            _stepTurnRate = Mathf.SmoothDamp(_stepTurnRate, turnRate, ref _stepTurnVelocity, _stepTurnSmoothTime, Mathf.Infinity, deltaTime);
            float stepTurn = Mathf.Abs(_stepTurnRate);
            bool isStepping = Speed > _movingThreshold || stepTurn > _turningThreshold;
            float cycle = Mathf.Clamp(Mathf.Max(Speed / _clipSpeed, stepTurn / _clipTurnRate), 1f, _maxCycleSpeed);
            _legs.SetMotion(_velocity, _stepTurnRate, position, _stanceTime / cycle, cycle);
            _animator.SetBool(MovingId, isStepping);
            _animator.SetFloat(StrideId, 0f);
            _animator.SetFloat(WalkSpeedId, cycle);
        }

        private float DirectionFactor(float forwardness) =>
            forwardness >= 0f ? Mathf.Lerp(_strafeFactor, 1f, forwardness) : Mathf.Lerp(_strafeFactor, _backwardFactor, -forwardness);

        // feelers around a round footprint: the part of the move that goes into a touched wall is dropped (the rest slides
        // along it), and whatever already sits inside the footprint pushes the boss back out, so it can always walk away
        private Vector3 Avoid(Vector3 wanted, out Vector3 pushOut)
        {
            pushOut = Vector3.zero;
            foreach (BossFeelerRing ring in _rings)
            {
                Vector3 origin = _root.position + Vector3.up * ring.Height;
                for (int i = 0; i < _probeCount; i++)
                {
                    Vector3 direction = Quaternion.Euler(0f, FullTurn * i / _probeCount, 0f) * Vector3.forward;
                    bool isHit = BossPhysics.SphereCast(origin, ring.ProbeRadius, direction, ring.Reach + _skin, _obstacleMask, true, out RaycastHit hit);
                    if (!isHit || hit.distance <= 0f || !ring.Blocks(hit.collider))
                    {
                        continue;
                    }

                    Vector3 away = Vector3.ProjectOnPlane(hit.normal, Vector3.up);
                    away = away.sqrMagnitude > MinInput ? away.normalized : -direction;
                    float into = -Vector3.Dot(wanted, away);
                    if (into > 0f)
                    {
                        wanted += away * into;
                    }

                    pushOut += away * Mathf.Max(0f, ring.Reach - hit.distance);
                }
            }

            return wanted;
        }
    }
}
