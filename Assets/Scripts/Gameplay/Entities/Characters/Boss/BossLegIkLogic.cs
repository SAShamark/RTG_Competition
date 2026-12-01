using System;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossLegIkLogic
    {
        private const int FrontRight = 0;
        private const int FrontLeft = 1;
        private const int RearRight = 2;
        private const int RearLeft = 3;
        private const int SoleProbes = 4;
        private const float MinLength = 0.0001f;
        private const float StompRelease = 0.9f;

        [SerializeField] private BossLeg[] _legs;
        [SerializeField] private LayerMask _groundMask = ~0;
        [SerializeField, Min(0f)] private float _probeUp = 1.6f;
        [SerializeField, Min(0f)] private float _probeDown = 1.6f;
        [SerializeField, Min(0f)] private float _soleRadius = 0.38f;
        [SerializeField, Min(0f)] private float _maxSoleStep = 0.5f;
        [SerializeField, Min(0f)] private float _plantHeight = 0.04f;
        [SerializeField, Min(0.01f)] private float _swingTime = 0.68f;
        [SerializeField, Range(0.1f, 1f)] private float _swingShare = 0.85f;
        [SerializeField, Min(0f)] private float _maxLockDrift = 1.5f;
        [SerializeField, Min(0f)] private float _groundRiseSpeed = 6f;
        [SerializeField, Min(0f)] private float _groundDropSpeed = 3f;
        [SerializeField, Min(0f)] private float _swingLookAhead = 0.35f;
        [SerializeField, Min(0f)] private float _normalFollowSpeed = 8f;
        [SerializeField, Range(0f, 60f)] private float _maxFootTilt = 25f;
        [SerializeField, Range(0.5f, 1f)] private float _reachLimit = 0.985f;

        private Transform _root;
        private Vector3 _velocity;
        private Vector3 _pivot;
        private float _turnRate;
        private float _leadTime;
        private float _swing;
        private LegState[] _states;

        public int Count => _legs.Length;
        public float Elevation { get; set; }

        public event Action<int, Vector3, Vector3> FootPlanted;

        public void Init(Transform root)
        {
            _root = root;
            _states = new LegState[_legs.Length];
            for (int i = 0; i < _legs.Length; i++)
            {
                BossLeg leg = _legs[i];
                Vector3 toRod = leg.PistonRod.position - leg.PistonCylinder.position;
                _states[i] = new LegState
                {
                    UpperLength = Vector3.Distance(leg.Thigh.position, leg.Shin.position),
                    LowerLength = Vector3.Distance(leg.Shin.position, leg.Foot.position),
                    YawAxis = leg.Hip.parent.InverseTransformDirection(root.up),
                    CylinderAim = leg.PistonCylinder.InverseTransformDirection(toRod).normalized,
                    RodAim = leg.PistonRod.InverseTransformDirection(-toRod).normalized,
                    RestHeight = root.InverseTransformPoint(leg.Foot.position).y,
                    Lock = leg.Foot.position,
                    Target = leg.Foot.position,
                    GroundHeight = root.position.y,
                    Normal = root.up
                };
            }
        }

        public void Reset()
        {
            for (int i = 0; i < _legs.Length; i++)
            {
                Vector3 foot = _legs[i].Foot.position;
                _states[i].Lock = foot;
                _states[i].Target = foot;
                _states[i].GroundHeight = _root.position.y;
                _states[i].Normal = _root.up;
                _states[i].IsPlanted = true;
                _states[i].Release = 0f;
                _states[i].Airborne = 0f;
            }
        }

        public void SetMotion(Vector3 velocity, float turnRate, Vector3 pivot, float stanceTime, float cycleSpeed)
        {
            _swing = _swingTime / cycleSpeed;
            _velocity = velocity;
            _turnRate = turnRate * Mathf.Deg2Rad;
            _pivot = pivot;
            _leadTime = stanceTime * 0.5f;
        }

        public bool IsPlanted(int index) => _states[index].IsPlanted;

        public Vector3 FootPosition(int index) => _legs[index].Foot.position;

        public Vector3 FootTarget(int index) => _states[index].Target;

        public float FootLift(int index) => _states[index].Lift;

        public float FootError(int index) => Vector3.Distance(_legs[index].Foot.position, _states[index].Target);

        public void GetGround(out float height, out Vector3 normal)
        {
            height = 0f;
            for (int i = 0; i < _states.Length; i++)
            {
                height += _states[i].GroundHeight;
            }

            height /= _states.Length;
            Vector3 first = GroundPoint(FrontLeft) - GroundPoint(RearRight);
            Vector3 second = GroundPoint(FrontRight) - GroundPoint(RearLeft);
            normal = Vector3.Cross(first, second).normalized;
            if (normal.y < 0f)
            {
                normal = -normal;
            }
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _legs.Length; i++)
            {
                Place(i, _legs[i], ref _states[i], deltaTime);
            }
        }

        private Vector3 GroundPoint(int index)
        {
            LegState state = _states[index];
            return new Vector3(state.Target.x, state.GroundHeight, state.Target.z);
        }

        private void Place(int index, BossLeg leg, ref LegState state, float deltaTime)
        {
            Vector3 animated = leg.Foot.position;
            Quaternion animatedRotation = leg.Foot.rotation;
            float lift = _root.InverseTransformPoint(animated).y - state.RestHeight;
            state.Lift = lift;
            bool isPlanted = lift < _plantHeight;
            bool isStomp = isPlanted && !state.IsPlanted && state.Release >= StompRelease;
            if (isPlanted && !state.IsPlanted)
            {
                state.Lock = new Vector3(state.Target.x, animated.y, state.Target.z);
            }

            state.Airborne = isPlanted ? 0f : state.Airborne + deltaTime;

            state.IsPlanted = isPlanted;
            Vector3 drift = animated - state.Lock;
            drift.y = 0f;
            if (drift.magnitude > _maxLockDrift)
            {
                state.Lock += drift.normalized * (drift.magnitude - _maxLockDrift);
            }

            // the foot lands ahead of its rest spot by half the distance the body covers during one stance; the rest of
            // the swing is added so the landing spot stays put in the world instead of sliding along with the body
            float remaining = isPlanted ? 0f : Mathf.Max(0f, _swing - state.Airborne);
            Vector3 lead = (_velocity + Vector3.Cross(Vector3.up * _turnRate, animated - _pivot)) * (_leadTime + remaining);
            lead.y = 0f;
            state.Release = isPlanted ? 0f : Mathf.Max(state.Release, Mathf.SmoothStep(0f, 1f, state.Airborne / (_swing * _swingShare)));
            Vector3 target = Vector3.Lerp(state.Lock, animated + lead, state.Release);
            float groundHeight = _root.position.y - Elevation;
            Vector3 groundNormal = _root.up;
            if (Probe(target, out RaycastHit hit))
            {
                groundHeight = hit.point.y;
                groundNormal = hit.normal;
                Vector3 forward = _root.forward * _soleRadius;
                Vector3 right = _root.right * _soleRadius;
                for (int i = 0; i < SoleProbes; i++)
                {
                    Vector3 corner = target + (i < SoleProbes / 2 ? forward : -forward) + (i % 2 == 0 ? right : -right);
                    if (Probe(corner, out RaycastHit edge) && edge.point.y - groundHeight < _maxSoleStep)
                    {
                        groundHeight = Mathf.Max(groundHeight, edge.point.y);
                    }
                }
            }

            if (!isPlanted && deltaTime > 0f)
            {
                Vector3 travel = target - state.Target;
                travel.y = 0f;
                Vector3 ahead = target + travel * (_swingLookAhead / deltaTime);
                if (Probe(ahead, out RaycastHit next) && next.point.y - groundHeight < _maxSoleStep)
                {
                    groundHeight = Mathf.Max(groundHeight, next.point.y);
                }
            }

            float followSpeed = groundHeight > state.GroundHeight ? _groundRiseSpeed : _groundDropSpeed;
            state.GroundHeight = Mathf.MoveTowards(state.GroundHeight, groundHeight, followSpeed * deltaTime);
            state.Normal = Vector3.Slerp(state.Normal, groundNormal, 1f - Mathf.Exp(-_normalFollowSpeed * deltaTime));
            target.y = state.GroundHeight + state.RestHeight + Mathf.Max(0f, lift) + Elevation;
            state.Target = target;
            if (isStomp)
            {
                FootPlanted?.Invoke(index, new Vector3(target.x, state.GroundHeight, target.z), groundNormal);
            }

            Quaternion tilt = Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(_root.up, state.Normal), _maxFootTilt);
            Solve(leg, state, target);
            leg.Foot.rotation = tilt * animatedRotation;
            Aim(leg.PistonCylinder, state.CylinderAim, leg.PistonRod.position);
            Aim(leg.PistonRod, state.RodAim, leg.PistonCylinder.position);
        }

        private bool Probe(Vector3 point, out RaycastHit hit)
        {
            Vector3 origin = new Vector3(point.x, _root.position.y - Elevation + _probeUp, point.z);
            return BossPhysics.Raycast(origin, Vector3.down, _probeUp + _probeDown, _groundMask, true, out hit);
        }

        private void Solve(BossLeg leg, LegState state, Vector3 target)
        {
            Transform hip = leg.Hip;
            Vector3 axis = hip.parent.TransformDirection(state.YawAxis);
            Vector3 current = Vector3.ProjectOnPlane(leg.Thigh.position - hip.position, axis);
            Vector3 wanted = Vector3.ProjectOnPlane(target - hip.position, axis);
            if (current.sqrMagnitude > MinLength && wanted.sqrMagnitude > MinLength)
            {
                hip.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(current, wanted, axis), axis) * hip.rotation;
            }

            Vector3 start = leg.Thigh.position;
            Vector3 toTarget = target - start;
            float upper = state.UpperLength;
            float lower = state.LowerLength;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upper - lower) + MinLength, (upper + lower) * _reachLimit);
            Vector3 direction = toTarget.normalized;
            Vector3 bend = Vector3.ProjectOnPlane(axis, direction).normalized;

            // law of cosines: angle at the thigh joint between the target line and the upper segment
            float cosine = Mathf.Clamp((upper * upper + distance * distance - lower * lower) / (2f * upper * distance), -1f, 1f);
            float sine = Mathf.Sqrt(1f - cosine * cosine);
            Vector3 knee = start + direction * (upper * cosine) + bend * (upper * sine);
            Vector3 ankle = start + direction * distance;

            leg.Thigh.rotation = Quaternion.FromToRotation(leg.Shin.position - start, knee - start) * leg.Thigh.rotation;
            leg.Shin.rotation = Quaternion.FromToRotation(leg.Foot.position - leg.Shin.position, ankle - leg.Shin.position) * leg.Shin.rotation;
        }

        private static void Aim(Transform part, Vector3 localAim, Vector3 point)
        {
            part.rotation = Quaternion.FromToRotation(part.TransformDirection(localAim), point - part.position) * part.rotation;
        }

        private struct LegState
        {
            public float UpperLength;
            public float LowerLength;
            public Vector3 YawAxis;
            public Vector3 CylinderAim;
            public Vector3 RodAim;
            public float RestHeight;
            public Vector3 Lock;
            public Vector3 Target;
            public float GroundHeight;
            public Vector3 Normal;
            public bool IsPlanted;
            public float Release;
            public float Airborne;
            public float Lift;
        }
    }
}
