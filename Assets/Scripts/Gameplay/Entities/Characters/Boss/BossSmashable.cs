using System;
using System.Collections.Generic;
using Services.Audio;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossSmashable : MonoBehaviour
    {
        private static readonly List<BossSmashable> ActiveList = new();
        private static readonly HashSet<Collider> IntactSet = new();

        [SerializeField] private Rigidbody[] _pieces = Array.Empty<Rigidbody>();
        [SerializeField] private Collider[] _intactColliders = Array.Empty<Collider>();
        [SerializeField] private GameObject[] _intactParts = Array.Empty<GameObject>();
        [SerializeField] private ParticleSystem[] _bursts = Array.Empty<ParticleSystem>();

        [Header("Contact")]
        [SerializeField, Min(0f)] private float _radius = 2.5f;
        [SerializeField] private bool _isProgressive;
        [SerializeField, Min(0f)] private float _pieceReach = 1.4f;
        [SerializeField] private bool _breaksOnBody;

        [Header("Force")]
        [SerializeField, Min(0f)] private float _push = 4.5f;
        [SerializeField, Min(0f)] private float _lift = 3.5f;
        [SerializeField, Min(0f)] private float _scatter = 1.5f;
        [SerializeField, Min(0f)] private float _spin = 5f;
        [SerializeField, Min(0.01f)] private float _falloffDistance = 4f;
        [SerializeField, Range(0f, 1f)] private float _farForce = 0.35f;

        [Header("Feedback")]
        [SerializeField] private SoundType _sound = SoundType.BossSmash;
        [SerializeField, Min(0f)] private float _soundInterval = 0.4f;
        [SerializeField, Min(0f)] private float _burstInterval = 0.12f;

        private bool[] _isFreed;
        private int _remaining;
        private float _lastSound = float.MinValue;
        private float _lastBurst = float.MinValue;
        private bool _isReleased;

        public static IReadOnlyList<BossSmashable> Active => ActiveList;

        public bool IsSmashed => _remaining == 0;
        public bool BreaksOnBody => _breaksOnBody;

        public static bool IsIntact(Collider collider) => IntactSet.Contains(collider);

        private void Awake()
        {
            _isFreed = new bool[_pieces.Length];
            _remaining = _pieces.Length;
        }

        private void OnEnable()
        {
            ActiveList.Add(this);
            if (!_isReleased)
            {
                foreach (Collider intact in _intactColliders)
                {
                    IntactSet.Add(intact);
                }
            }

            foreach (Rigidbody piece in _pieces)
            {
                foreach (Collider part in piece.GetComponentsInChildren<Collider>(true))
                {
                    IntactSet.Add(part);
                }
            }
        }

        private void OnDisable()
        {
            ActiveList.Remove(this);
            foreach (Collider intact in _intactColliders)
            {
                IntactSet.Remove(intact);
            }

            foreach (Rigidbody piece in _pieces)
            {
                if (piece == null)
                {
                    continue;
                }

                foreach (Collider part in piece.GetComponentsInChildren<Collider>(true))
                {
                    IntactSet.Remove(part);
                }
            }
        }

        public void Touch(Vector3 point, Vector3 from, float reach)
        {
            if (IsSmashed)
            {
                return;
            }

            Vector3 offset = point - transform.position;
            offset.y = 0f;
            float range = _radius + reach;
            if (offset.sqrMagnitude > range * range)
            {
                return;
            }

            float pieceRange = _isProgressive ? _pieceReach + reach : float.MaxValue;
            bool hasFreed = false;
            for (int i = 0; i < _pieces.Length; i++)
            {
                if (_isFreed[i])
                {
                    continue;
                }

                Rigidbody piece = _pieces[i];
                Vector3 toPiece = piece.transform.position - point;
                toPiece.y = 0f;
                float distance = toPiece.magnitude;
                if (distance > pieceRange)
                {
                    continue;
                }

                Free(i, from, distance);
                hasFreed = true;
            }

            if (hasFreed)
            {
                React(point);
            }
        }

        public void Clear()
        {
            if (IsSmashed)
            {
                return;
            }

            Release();
            for (int i = 0; i < _pieces.Length; i++)
            {
                _isFreed[i] = true;
                _pieces[i].gameObject.SetActive(false);
            }

            _remaining = 0;
        }

        private void Free(int index, Vector3 from, float distance)
        {
            Release();
            _isFreed[index] = true;
            _remaining--;
            Rigidbody piece = _pieces[index];
            piece.gameObject.SetActive(true);
            Vector3 away = piece.transform.position - from;
            away.y = 0f;
            float strength = Mathf.Lerp(1f, _farForce, Mathf.Clamp01(distance / _falloffDistance));
            piece.isKinematic = false;
            piece.AddForce((away.normalized * _push + Vector3.up * _lift) * strength + UnityEngine.Random.insideUnitSphere * _scatter, ForceMode.VelocityChange);
            piece.AddTorque(UnityEngine.Random.insideUnitSphere * _spin, ForceMode.VelocityChange);
        }

        private void React(Vector3 point)
        {
            float time = Time.unscaledTime;
            if (time - _lastBurst >= _burstInterval)
            {
                _lastBurst = time;
                foreach (ParticleSystem burst in _bursts)
                {
                    burst.transform.position = new Vector3(point.x, burst.transform.position.y, point.z);
                    burst.Play(true);
                }
            }

            if (time - _lastSound >= _soundInterval && AudioService.Instance != null)
            {
                _lastSound = time;
                AudioService.Instance.PlayAt(_sound, point);
            }
        }

        private void Release()
        {
            if (_isReleased)
            {
                return;
            }

            _isReleased = true;
            foreach (Collider intact in _intactColliders)
            {
                intact.enabled = false;
                IntactSet.Remove(intact);
            }

            foreach (GameObject part in _intactParts)
            {
                part.SetActive(false);
            }
        }
    }
}
