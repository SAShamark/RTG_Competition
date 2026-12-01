using System;
using Services;
using Unity.Cinemachine;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossPilotControl : MonoBehaviour
    {
        [SerializeField] private BossMechControl _boss;
        [SerializeField] private CinemachineCamera _camera;

        [Header("Orbit")]
        [SerializeField, Min(0f)] private float _distance = 11f;
        [SerializeField, Min(0f)] private float _minDistance = 3.5f;
        [SerializeField, Min(0f)] private float _pivotHeight = 5.6f;
        [SerializeField] private Vector2 _pitchRange = new(-14f, 55f);
        [SerializeField] private float _startPitch = 14f;
        [SerializeField, Min(0f)] private float _sensitivity = 0.12f;
        [SerializeField] private LayerMask _cameraMask = ~0;
        [SerializeField, Min(0f)] private float _cameraRadius = 0.4f;
        [SerializeField] private BossCameraOccluders _occluders = new();

        [Header("Aim")]
        [SerializeField] private LayerMask _aimMask = ~0;
        [SerializeField, Min(0f)] private float _aimDistance = 90f;

        private float _yaw;
        private float _pitch;
        private bool _isControlled;

        public bool IsActive { get; private set; }

        public event Action ExitRequested;

        public void Begin()
        {
            IsActive = true;
            _isControlled = true;
            _yaw = _boss.transform.eulerAngles.y;
            _pitch = _startPitch;
            PlaceCamera();
            _camera.gameObject.SetActive(true);
            _boss.SetStrafing(true);
            Cursor.lockState = CursorLockMode.Locked;
        }

        public void SetControlled(bool isControlled)
        {
            _isControlled = isControlled;
            if (!isControlled)
            {
                Release();
            }
        }

        public void End()
        {
            IsActive = false;
            _isControlled = false;
            _camera.gameObject.SetActive(false);
            _boss.SetStrafing(false);
            _occluders.Clear();
            Release();
        }

        private void Update()
        {
            if (!IsActive || PauseController.IsPaused)
            {
                return;
            }

            Vector2 look = GameInput.Look * _sensitivity;
            _yaw += look.x;
            _pitch = Mathf.Clamp(_pitch - look.y, _pitchRange.x, _pitchRange.y);
            if (_isControlled)
            {
                Drive();
            }
        }

        private void LateUpdate()
        {
            if (IsActive)
            {
                PlaceCamera();
            }
        }

        private void Drive()
        {
            Quaternion heading = Quaternion.Euler(0f, _yaw, 0f);
            Vector2 input = GameInput.Move;
            Vector3 move = heading * new Vector3(input.x, 0f, input.y);
            _boss.Move(move);

            Transform view = _camera.transform;
            Vector3 origin = view.position + view.forward * _distance;
            bool hasHit = BossPhysics.Raycast(origin, view.forward, _aimDistance, _aimMask, false, out RaycastHit hit);
            Vector3 aim = hasHit ? hit.point : origin + view.forward * _aimDistance;
            _boss.AimAt(aim);
            _boss.Face(heading * Vector3.forward);

            _boss.SetTrigger(GameInput.IsPrimaryHeld);

            if (GameInput.SecondaryPressed)
            {
                _boss.TryLaunchMissiles(aim, hasHit ? hit.normal : Vector3.up);
            }

            if (GameInput.ElementSwitchPressed)
            {
                _boss.TrySwitchMode();
            }

            if (GameInput.JumpPressed)
            {
                _boss.TryJump();
            }

            if (GameInput.InteractPressed && !_boss.IsJumping)
            {
                ExitRequested?.Invoke();
            }
        }

        private void Release()
        {
            _boss.Stop();
            _boss.SetTrigger(false);
            _boss.ClearFacing();
            _boss.ClearAim();
        }

        private void PlaceCamera()
        {
            Quaternion rotation = Quaternion.Euler(_pitch, _yaw, 0f);
            Vector3 pivot = _boss.transform.position + Vector3.up * _pivotHeight;
            Vector3 back = rotation * Vector3.back;
            float distance = _distance;
            if (BossPhysics.SphereCast(pivot, _cameraRadius, back, _distance, _cameraMask, false, out RaycastHit hit))
            {
                distance = Mathf.Max(hit.distance, _minDistance);
            }

            Vector3 position = pivot + back * distance;
            _camera.transform.SetPositionAndRotation(position, rotation);
            _occluders.Tick(position, pivot);
        }
    }
}
