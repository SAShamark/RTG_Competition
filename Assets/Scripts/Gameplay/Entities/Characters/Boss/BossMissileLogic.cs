using System;
using Services;
using Services.Audio;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossMissileLogic
    {
        private enum Phase
        {
            Ready = 0,
            Opening = 1,
            Launching = 2,
            Closing = 3,
        }

        private const float GoldenAngle = 137.5f;
        private const float FullTurn = 360f;
        private const int Sides = 2;
        private const int WallProbes = 4;
        private const int Opposite = WallProbes / 2;
        private const float Half = 0.5f;

        private const int GroundRank = 1;

        private static readonly Vector3[] FitPoints = new Vector3[WallProbes];
        private static readonly float[] FitHeights = new float[WallProbes];

        [SerializeField] private BossMissile[] _missiles;
        [SerializeField] private BossAreaStrike _barrage;
        [SerializeField] private BossAreaStrike _frostBarrage;
        [SerializeField, Min(0f)] private float _openTime = 0.95f;
        [SerializeField, Min(0.01f)] private float _launchInterval = 0.09f;
        [SerializeField, Min(0f)] private float _closeDelay = 0.7f;
        [SerializeField, Min(0f)] private float _reloadTime = 8f;
        [SerializeField, Min(0f)] private float _spread = 3.6f;
        [SerializeField, Min(0f)] private float _groundProbe = 4f;
        [SerializeField, Min(0f)] private float _zoneProbe = 40f;
        [SerializeField, Min(0f)] private float _zoneLift = 0.5f;
        [SerializeField] private LayerMask _groundMask = ~0;
        [SerializeField, Range(0f, 1f)] private float _floorDot = 0.7f;
        [SerializeField, Min(0f)] private float _zoneStandOff = 0.05f;
        [SerializeField, Min(0f)] private float _wallProbeRadius = 2f;
        [SerializeField, Min(0.01f)] private float _wallProbeDepth = 1.5f;
        [SerializeField, Range(1, WallProbes)] private int _wallHitsNeeded = 3;
        [SerializeField, Min(0.01f)] private float _fitDepth = 2.5f;
        [SerializeField, Min(0f)] private float _fitTolerance = 0.25f;
        [SerializeField, Range(0f, 1f)] private float _fitDot = 0.85f;
        [SerializeField] private SoundType _launchSound = SoundType.BossMissileLaunch;

        private BossAreaStrike _zone;
        private Phase _phase;
        private float _timer;
        private float _twist;
        private int _launched;
        private Vector3 _target;
        private Vector3 _normal;
        private bool _isFrost;
        private float _sinceLaunch;

        public bool IsReady => _phase == Phase.Ready;
        public float ReloadLeft => IsReady ? 0f : Mathf.Max(0f, CycleTime - _sinceLaunch);
        public float ReloadProgress => IsReady ? 1f : Mathf.Clamp01(_sinceLaunch / CycleTime);

        private float CycleTime => _openTime + _launchInterval * _missiles.Length + _closeDelay + _reloadTime;

        public event Action<bool> HatchesRequested;

        public bool TryLaunch(Vector3 target, Vector3 normal, BossMode mode)
        {
            if (!IsReady)
            {
                return false;
            }

            _sinceLaunch = 0f;
            bool isFloor = normal.y >= _floorDot || !IsWall(target, normal);
            _normal = isFloor ? Vector3.up : normal;
            // a steep surface that is not a wall drops the zone in front of it, so it lands on the ground, not on a ledge
            Vector3 drop = normal.y < _floorDot ? Vector3.ProjectOnPlane(normal, Vector3.up).normalized * _wallProbeRadius : Vector3.zero;
            _target = isFloor ? Ground(target + drop + Vector3.up * _zoneLift, _zoneProbe, target) : target;
            Fit(isFloor);
            _twist = UnityEngine.Random.value * FullTurn;
            _isFrost = mode == BossMode.Water;
            _zone = PrefabPool.Take(_isFrost ? _frostBarrage : _barrage, _target + _normal * _zoneStandOff, Quaternion.FromToRotation(Vector3.up, _normal));
            Enter(Phase.Opening);
            HatchesRequested?.Invoke(true);
            return true;
        }

        public void Tick(float deltaTime)
        {
            _timer += deltaTime;
            _sinceLaunch += deltaTime;
            switch (_phase)
            {
                case Phase.Opening:
                    if (_timer >= _openTime)
                    {
                        _launched = 0;
                        Enter(Phase.Launching);
                    }

                    break;
                case Phase.Launching:
                    while (_launched < _missiles.Length && _timer >= _launchInterval * _launched)
                    {
                        Launch(_launched++);
                    }

                    if (_launched == _missiles.Length && _timer >= _launchInterval * _launched + _closeDelay)
                    {
                        HatchesRequested?.Invoke(false);
                        Enter(Phase.Closing);
                    }

                    break;
                case Phase.Closing:
                    if (_timer >= _reloadTime && !IsAnyFlying())
                    {
                        Reload();
                        Enter(Phase.Ready);
                    }

                    break;
            }
        }

        private void Launch(int order)
        {
            int perSide = _missiles.Length / Sides;
            BossMissile missile = _missiles[order % Sides * perSide + order / Sides];
            Vector3 origin = missile.transform.position;
            missile.Launch(_zone, Scatter(order), _normal, _isFrost);
            if (AudioService.Instance != null)
            {
                AudioService.Instance.PlayAt(_launchSound, origin);
            }
        }

        // sunflower pattern: equal-area rings, golden-angle turns, so the volley covers the whole circle evenly
        private Vector3 Scatter(int order)
        {
            float radius = _spread * Mathf.Sqrt((order + 0.5f) / _missiles.Length);
            Vector3 offset = Quaternion.Euler(0f, _twist + GoldenAngle * order, 0f) * Vector3.forward * radius;
            Vector3 point = _target + Quaternion.FromToRotation(Vector3.up, _normal) * offset;
            return BossPhysics.Raycast(point + _normal * _groundProbe, -_normal, _groundProbe * 2f, _groundMask, true, out RaycastHit hit) ? hit.point : point;
        }

        // a ring only stands upright on a real wall: a post, a car side or an ice crystal under the crosshair does not count,
        // while a facade with recessed windows and balconies does (deep probes, one miss allowed)
        private bool IsWall(Vector3 point, Vector3 normal)
        {
            Quaternion frame = Quaternion.FromToRotation(Vector3.up, normal);
            int hits = 0;
            for (int i = 0; i < WallProbes; i++)
            {
                Vector3 offset = frame * (Quaternion.Euler(0f, FullTurn * i / WallProbes, 0f) * Vector3.forward * _wallProbeRadius);
                Vector3 origin = point + offset + normal * _wallProbeDepth;
                if (BossPhysics.Raycast(origin, -normal, _wallProbeDepth * 2f, _groundMask, true, out _))
                {
                    hits++;
                }
            }

            return hits >= _wallHitsNeeded;
        }

        // the zone lies in the plane through four probes around the target: it follows a slope or a leaning facade,
        // and a prop under the crosshair no longer tilts it; on uneven ground it only sinks to the level most probes agree on
        private void Fit(bool isFloor)
        {
            Quaternion frame = Quaternion.FromToRotation(Vector3.up, _normal);
            int hits = 0;
            for (int i = 0; i < WallProbes; i++)
            {
                Vector3 offset = frame * (Quaternion.Euler(0f, FullTurn * i / WallProbes, 0f) * Vector3.forward * _wallProbeRadius);
                Vector3 origin = _target + offset + _normal * _fitDepth;
                if (BossPhysics.Raycast(origin, -_normal, _fitDepth * 2f, _groundMask, true, out RaycastHit hit))
                {
                    FitPoints[hits] = hit.point;
                    FitHeights[hits] = Vector3.Dot(hit.point - _target, _normal);
                    hits++;
                }
            }

            if (hits == WallProbes && TryFitPlane())
            {
                return;
            }

            if (isFloor && hits > GroundRank)
            {
                Array.Sort(FitHeights, 0, hits);
                _target += _normal * Mathf.Min(0f, FitHeights[GroundRank]);
            }
        }

        private bool TryFitPlane()
        {
            Vector3 middle = Vector3.Lerp(FitPoints[0], FitPoints[Opposite], Half);
            Vector3 crossMiddle = Vector3.Lerp(FitPoints[1], FitPoints[Opposite + 1], Half);
            Vector3 fitted = Vector3.Cross(FitPoints[0] - FitPoints[Opposite], FitPoints[1] - FitPoints[Opposite + 1]).normalized;
            if (Vector3.Dot(fitted, _normal) < 0f)
            {
                fitted = -fitted;
            }

            if (Mathf.Abs(Vector3.Dot(middle - crossMiddle, fitted)) > _fitTolerance || Vector3.Dot(fitted, _normal) < _fitDot)
            {
                return false;
            }

            _target -= fitted * Vector3.Dot(_target - middle, fitted);
            _normal = fitted;
            return true;
        }

        private Vector3 Ground(Vector3 origin, float distance, Vector3 fallback)
        {
            return BossPhysics.Raycast(origin, Vector3.down, distance, _groundMask, true, out RaycastHit hit) ? hit.point : fallback;
        }

        private bool IsAnyFlying()
        {
            foreach (BossMissile missile in _missiles)
            {
                if (missile.IsFlying)
                {
                    return true;
                }
            }

            return false;
        }

        private void Reload()
        {
            foreach (BossMissile missile in _missiles)
            {
                missile.Reload();
            }
        }

        private void Enter(Phase phase)
        {
            _phase = phase;
            _timer = 0f;
        }
    }
}
