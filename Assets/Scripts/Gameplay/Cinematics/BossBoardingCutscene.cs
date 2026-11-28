using System;
using Gameplay.Entities.Characters.Boss;
using Gameplay.Entities.Characters.Player;
using Services;
using Unity.Cinemachine;
using UnityEngine;

namespace Gameplay.Cinematics
{
    public sealed class BossBoardingCutscene : CinematicBase
    {
        [SerializeField] private BossMechControl _boss;
        [SerializeField] private CinemachineCamera _camera;

        [Header("Timing")]
        [SerializeField, Min(0.01f)] private float _approachTime = 0.9f;
        [SerializeField, Min(0.01f)] private float _climbTime = 1.9f;
        [SerializeField, Min(0.01f)] private float _settleTime = 1.1f;
        [SerializeField, Min(0f)] private float _insideTime = 5.2f;
        [SerializeField, Min(0f)] private float _standTime = 1.9f;

        [Header("Pilot path")]
        [SerializeField, Min(0f)] private float _eyeHeight = 1.65f;
        [SerializeField, Min(0f)] private float _groundStandOff = 0.7f;
        [SerializeField, Min(0f)] private float _exitStandOff = 1.4f;
        [SerializeField, Min(0f)] private float _ladderStandOff = 0.45f;
        [SerializeField, Min(0f)] private float _topEyeHeight = 0.9f;
        [SerializeField, Min(0f)] private float _seatEyeHeight = 0.62f;
        [SerializeField, Min(0f)] private float _climbBob = 0.06f;
        [SerializeField, Min(1f)] private float _climbSteps = 5f;
        [SerializeField, Range(10f, 100f)] private float _pilotFieldOfView = 70f;

        [Header("Inside the cabin")]
        [SerializeField] private Vector2 _lookDownWindow = new(0.25f, 0.8f);
        [SerializeField] private Vector2 _handsWindow = new(0.7f, 0.85f);
        [SerializeField] private Vector2 _monitorWindow = new(2f, 1f);
        [SerializeField] private Vector2 _lookUpWindow = new(2.1f, 0.9f);
        [SerializeField] private float _handsPitch = 48f;
        [SerializeField] private float _monitorPitch = 6f;
        [SerializeField, Min(0f)] private float _monitorOvershoot = 1.4f;

        [Header("Stand-up shot")]
        [SerializeField] private Vector3 _standShotFrom = new(5.5f, 1.1f, 9f);
        [SerializeField] private Vector3 _standShotTo = new(4.6f, 1.5f, 8f);
        [SerializeField, Min(0f)] private float _standLookHeight = 3f;
        [SerializeField, Range(10f, 100f)] private float _standFieldOfView = 42f;

        [SerializeField] private CinematicSettings _settings = new(0.3f, 0.3f);
        [SerializeField] private SubtitleCue[] _subtitles = Array.Empty<SubtitleCue>();

        private FirstPersonController _player;
        private Vector3 _start;
        private Quaternion _startRotation;
        private Vector3 _ground;
        private Vector3 _top;
        private Vector3 _exitPoint;
        private bool _hasClosed;

        public bool IsEntering { get; private set; }

        public override CinematicSettings Settings => _settings;
        public override SubtitleCue[] Subtitles => _subtitles;
        protected override float Duration => IsEntering ? PathTime + _insideTime + _standTime : PathTime;

        private float PathTime => _approachTime + _climbTime + _settleTime;
        private Vector3 SeatEye => _boss.Seat.position + Vector3.up * _seatEyeHeight;
        private Vector3 Outward => Vector3.ProjectOnPlane(_boss.transform.forward, Vector3.up).normalized;

        public void Play(FirstPersonController player, bool isEntering)
        {
            if (!TryBegin())
            {
                return;
            }

            _player = player;
            _player.enabled = false;
            IsEntering = isEntering;
            _hasClosed = false;

            Vector3 foot = _boss.LadderFoot;
            _ground = foot + Outward * _groundStandOff + Vector3.up * _eyeHeight;
            _top = _boss.LadderTop + Outward * _ladderStandOff + Vector3.up * _topEyeHeight;
            _exitPoint = foot + Outward * _exitStandOff;
            _start = _player.Head.position;
            _startRotation = _player.Head.rotation;

            Apply(0f);
            _camera.gameObject.SetActive(true);
            PlayClock();
        }

        public override void Skip()
        {
            Close();
            base.Skip();
        }

        private void Update()
        {
            if (!IsPlaying)
            {
                return;
            }

            Apply(ElapsedTime);
            StopAtEnd();
        }

        private void Apply(float time)
        {
            if (!IsEntering)
            {
                Walk(PathTime - time, true);
                return;
            }

            if (time < PathTime)
            {
                Walk(time, false);
                return;
            }

            Close();
            float inside = time - PathTime;
            if (inside < _insideTime)
            {
                float pitch = Mathf.Lerp(_handsPitch * Window(inside, _lookDownWindow), _monitorPitch, Window(inside, _lookUpWindow));
                _boss.SetPilotView(Window(inside, _handsWindow), Easing.OutBack(Mathf.Clamp01((inside - _monitorWindow.x) / _monitorWindow.y), _monitorOvershoot));
                _camera.Lens.FieldOfView = _pilotFieldOfView;
                _camera.transform.SetPositionAndRotation(SeatEye, Quaternion.LookRotation(Outward) * Quaternion.Euler(pitch, 0f, 0f));
                return;
            }

            _boss.SetPilotView(0f, 0f);
            float k = Easing.Smooth(Mathf.Clamp01((inside - _insideTime) / _standTime));
            Transform root = _boss.transform;
            Vector3 position = root.TransformPoint(Vector3.Lerp(_standShotFrom, _standShotTo, k));
            _camera.Lens.FieldOfView = _standFieldOfView;
            _camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(root.position + Vector3.up * _standLookHeight - position));
        }

        private void Walk(float time, bool isLeaving)
        {
            Vector3 seat = SeatEye;
            Quaternion inward = Quaternion.LookRotation(seat - _top);
            Quaternion outward = Quaternion.LookRotation(Outward);
            Vector3 from = isLeaving ? _exitPoint + Vector3.up * _eyeHeight : _start;
            Quaternion fromRotation = isLeaving ? outward : _startRotation;
            Quaternion climbRotation = isLeaving ? outward : inward;
            Vector3 position;
            Quaternion rotation;
            if (time < _approachTime)
            {
                float k = Easing.Smooth(Mathf.Clamp01(time / _approachTime));
                position = Vector3.Lerp(from, _ground, k);
                rotation = Quaternion.Slerp(fromRotation, climbRotation, k);
            }
            else if (time < _approachTime + _climbTime)
            {
                float k = (time - _approachTime) / _climbTime;
                position = Vector3.Lerp(_ground, _top, k) + Vector3.up * (_climbBob * Mathf.Abs(Mathf.Sin(k * _climbSteps * Mathf.PI)));
                rotation = climbRotation;
            }
            else
            {
                float k = Easing.Smooth(Mathf.Clamp01((time - _approachTime - _climbTime) / _settleTime));
                position = Vector3.Lerp(_top, seat, k);
                rotation = Quaternion.Slerp(climbRotation, outward, k);
            }

            _camera.Lens.FieldOfView = _pilotFieldOfView;
            _camera.transform.SetPositionAndRotation(position, rotation);
        }

        private static float Window(float time, Vector2 window) => Easing.Smooth((time - window.x) / window.y);

        private void Close()
        {
            if (!IsEntering || _hasClosed)
            {
                return;
            }

            _hasClosed = true;
            _boss.CloseCockpit();
        }

        protected override void OnStopped()
        {
            _camera.gameObject.SetActive(false);
            _boss.SetPilotView(0f, 0f);
            if (IsEntering)
            {
                return;
            }

            _player.Teleport(_exitPoint, Quaternion.LookRotation(Outward));
            _player.enabled = true;
        }
    }
}
