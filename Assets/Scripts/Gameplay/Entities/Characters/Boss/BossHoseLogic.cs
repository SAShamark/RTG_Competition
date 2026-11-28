using System;
using System.Collections.Generic;
using Gameplay.Effects.WaterStream;
using Gameplay.Entities.Interactive;
using Gameplay.Entities.Interactive.Items;
using Services.Audio;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossHoseJet
    {
        [SerializeField] private Transform _muzzle;
        [SerializeField] private WaterStreamVisual _stream;
        [SerializeField] private WaterJetPath _path = new();

        private float _reach;
        private float _cut;

        public WaterJetPath Path => _path;
        public WaterStreamVisual Stream => _stream;
        public Transform Muzzle => _muzzle;
        public float Reach => _reach;
        public bool IsLanded => _reach > _cut && _reach >= _path.Length;

        public void Init() => _path.Init();

        public void Open()
        {
            _reach = 0f;
            _cut = 0f;
        }

        public void Spray(Vector3 target, Transform owner, float deltaTime)
        {
            Vector3 origin = _muzzle.position;
            _path.Trace(origin, (target - origin).normalized, 1f, owner);
            _reach = Mathf.Min(_reach + _path.Speed * deltaTime, _path.Length);
        }

        public void Close(float deltaTime) => _cut = Mathf.Min(_cut + _path.Speed * deltaTime, _reach);

        public void Show(float deltaTime) => _stream.Show(_path, _cut, _reach, IsLanded, deltaTime);
    }

    [Serializable]
    public sealed class BossHoseLogic
    {
        private const int Neighbours = 8;
        private const float FullTurn = 360f;

        [SerializeField] private BossHoseJet[] _jets;
        [SerializeField, Min(0f)] private float _defaultRange = 30f;

        [Header("Dousing")]
        [SerializeField, Min(0f)] private float _power = 4f;
        [SerializeField, Min(0f)] private float _splashRadius = 3.2f;
        [SerializeField, Min(0f)] private float _streamRadius = 1.4f;
        [SerializeField, Range(0f, 1f)] private float _edgePowerFactor = 0.35f;
        [SerializeField, Min(0f)] private float _fireCentreHeight = 0.6f;

        [Header("Runoff")]
        [SerializeField, Min(0f)] private float _flowRate = 14f;
        [SerializeField, Min(0f)] private float _poolRadius = 2.6f;
        [SerializeField, Min(1)] private int _poolSplashes = 4;
        [SerializeField, Range(0f, 1f)] private float _floorDot = 0.95f;
        [SerializeField, Min(0f)] private float _tileReach = 6f;
        [SerializeField, Min(0f)] private float _tileRelay = 1f;
        [SerializeField] private WaterTraceLayer _traces = new();
        [SerializeField, Min(0f)] private float _pushForce = 160f;

        [Header("Sound")]
        [SerializeField] private SoundType _loopSound = SoundType.HoseSprayLoop;
        [SerializeField] private SoundType _startSound = SoundType.BossShotWater;
        [SerializeField] private SoundType _stopSound = SoundType.HoseSprayStop;

        private Transform _root;
        private ISoundLoop _loop = SilentLoop.Instance;
        private Vector3 _laidAround = Vector3.positiveInfinity;

        public bool IsSpraying { get; private set; }

        public void Init(Transform root)
        {
            _root = root;
            foreach (BossHoseJet jet in _jets)
            {
                jet.Init();
            }
        }

        public void Dispose() => _loop.Stop();

        public void Tick(bool wantsToSpray, bool hasTarget, Vector3 target, float deltaTime)
        {
            if (wantsToSpray != IsSpraying)
            {
                SetSpraying(wantsToSpray);
            }

            foreach (BossHoseJet jet in _jets)
            {
                if (IsSpraying)
                {
                    Vector3 point = hasTarget ? target : jet.Muzzle.position + jet.Muzzle.forward * _defaultRange;
                    jet.Spray(point, _root, deltaTime);
                }
                else
                {
                    jet.Close(deltaTime);
                }

                jet.Show(deltaTime);
                if (IsSpraying && jet.IsLanded)
                {
                    Douse(jet, deltaTime);
                    Soak(jet.Path, deltaTime);
                }
            }
        }

        private void SetSpraying(bool isSpraying)
        {
            IsSpraying = isSpraying;
            if (isSpraying)
            {
                foreach (BossHoseJet jet in _jets)
                {
                    jet.Open();
                }
            }

            if (AudioService.Instance == null)
            {
                return;
            }

            Vector3 mouth = _jets[0].Muzzle.position;
            _loop.Stop();
            _loop = isSpraying ? AudioService.Instance.PlayLoop(_loopSound, _jets[0].Muzzle) : SilentLoop.Instance;
            AudioService.Instance.PlayAt(isSpraying ? _startSound : _stopSound, mouth);
        }

        private void Douse(BossHoseJet jet, float deltaTime)
        {
            WaterJetPath path = jet.Path;
            IReadOnlyList<FireSource> fires = FireSource.Active;
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                FireSource fire = fires[i];
                if (fire.IsOut)
                {
                    continue;
                }

                Vector3 centre = fire.transform.position + Vector3.up * _fireCentreHeight;
                float splash = path.HasImpact ? Falloff(Vector3.Distance(centre, path.ImpactPoint), _splashRadius) : 0f;
                float factor = Mathf.Max(splash, Falloff(path.DistanceTo(centre, jet.Reach), _streamRadius));
                if (factor <= 0f)
                {
                    continue;
                }

                fire.Douse(_power * factor, deltaTime);
                jet.Stream.Steam(centre, deltaTime);
            }
        }

        private void Soak(WaterJetPath path, float deltaTime)
        {
            if (!path.HasImpact)
            {
                return;
            }

            BossAreaStrike.Soak(path.ImpactPoint, _splashRadius, deltaTime);
            float litres = _flowRate * deltaTime;
            if (path.ImpactNormal.y < _floorDot)
            {
                _traces.Wet(path.ImpactCollider, path.ImpactPoint, path.ImpactNormal, litres);
            }
            else
            {
                LayAround(path);

                for (int i = 0; i < _poolSplashes; i++)
                {
                    Vector2 offset = UnityEngine.Random.insideUnitCircle * _poolRadius;
                    Vector3 point = path.ImpactPoint + new Vector3(offset.x, 0f, offset.y);
                    _traces.Wet(path.ImpactCollider, point, path.ImpactNormal, litres / _poolSplashes);
                }
            }

            ToolImpact.Apply(path.ImpactCollider, new ToolHit(ToolHitKind.Water, path.ImpactPoint, path.ImpactDirection, _pushForce * deltaTime));
        }

        // the neighbouring puddle tiles are laid ahead of the water, otherwise it stops dead at a tile border
        private void LayAround(WaterJetPath path)
        {
            if ((path.ImpactPoint - _laidAround).sqrMagnitude < _tileRelay * _tileRelay)
            {
                return;
            }

            _laidAround = path.ImpactPoint;
            for (int i = 0; i < Neighbours; i++)
            {
                Vector3 around = Quaternion.Euler(0f, FullTurn * i / Neighbours, 0f) * Vector3.forward * _tileReach;
                _traces.Prepare(path.ImpactCollider, path.ImpactPoint + around, path.ImpactNormal);
            }
        }

        private float Falloff(float distance, float radius) =>
            distance > radius ? 0f : Mathf.Lerp(1f, _edgePowerFactor, distance / radius);
    }
}
