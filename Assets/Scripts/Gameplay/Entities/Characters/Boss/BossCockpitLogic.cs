using System;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossCockpitLogic
    {
        private const float MinExtension = 0.001f;

        private static readonly int CockpitId = Animator.StringToHash("Cockpit");
        private static readonly int HatchesId = Animator.StringToHash("Hatches");
        private static readonly int OpenState = Animator.StringToHash("CockpitOpen");
        private static readonly int WaitState = Animator.StringToHash("CockpitWait");
        private static readonly int CloseState = Animator.StringToHash("CockpitClose");

        [SerializeField] private Transform _ladder;
        [SerializeField] private Transform _ladderLower;
        [SerializeField] private Transform _seat;
        [SerializeField] private LayerMask _groundMask = ~0;
        [SerializeField, Min(0f)] private float _lowerLength = 1.12f;
        [SerializeField, Min(0.01f)] private float _animatedExtension = 0.43f;
        [SerializeField, Min(0f)] private float _maxExtension = 0.95f;
        [SerializeField, Min(0f)] private float _probeLength = 4f;

        private Animator _animator;
        private Vector3 _axis;
        private Vector3 _lowerRest;
        private bool _isRequested;
        private bool _wasInSequence;

        public bool IsOpen { get; private set; }
        public bool IsBusy => _isRequested || _wasInSequence;
        public bool IsRequested => _isRequested;
        public Transform Seat => _seat;
        public Vector3 LadderTop => _ladder.position;
        public Vector3 LadderFoot => _ladderLower.position + _ladder.TransformDirection(_axis) * _lowerLength;

        public event Action Opened;
        public event Action Closed;

        public void Init(Transform root, Animator animator)
        {
            _animator = animator;
            _axis = _ladder.InverseTransformDirection(root.forward);
            _lowerRest = _ladderLower.localPosition;
        }

        public void SetOpen(bool isOpen)
        {
            _isRequested = isOpen;
            _animator.SetBool(CockpitId, isOpen);
        }

        public void SetHatches(bool isOpen) => _animator.SetBool(HatchesId, isOpen);

        public void Tick()
        {
            int state = _animator.GetCurrentAnimatorStateInfo(0).shortNameHash;
            bool isWaiting = state == WaitState;
            bool isInSequence = isWaiting || state == OpenState || state == CloseState;
            if (isWaiting && !IsOpen)
            {
                IsOpen = true;
                Opened?.Invoke();
            }
            else if (!isWaiting && IsOpen)
            {
                IsOpen = false;
            }

            if (_wasInSequence && !isInSequence)
            {
                Closed?.Invoke();
            }

            _wasInSequence = isInSequence;
        }

        public void LateTick()
        {
            Vector3 animated = _ladderLower.localPosition - _lowerRest;
            float extension = Vector3.Dot(animated, _axis);
            if (extension < MinExtension)
            {
                return;
            }

            Vector3 direction = _ladder.TransformDirection(_axis);
            if (!BossPhysics.Raycast(_ladder.position, direction, _probeLength, _groundMask, true, out RaycastHit hit))
            {
                return;
            }

            float wanted = Mathf.Clamp(hit.distance - _lowerLength - Vector3.Dot(_lowerRest, _axis), 0f, _maxExtension);
            float weight = Mathf.Clamp01(extension / _animatedExtension);
            _ladderLower.localPosition = _lowerRest + animated + _axis * (wanted * weight - extension);
        }
    }
}
