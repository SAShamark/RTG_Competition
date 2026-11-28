using System;
using Gameplay.Entities.Characters.Boss;
using Gameplay.Entities.Characters.Player;
using Services;
using Unity.Cinemachine;
using UnityEngine;

namespace Gameplay.Cinematics
{
    [Serializable]
    public sealed class BossArrivalShot
    {
        [SerializeField] private Transform _from;
        [SerializeField] private Transform _to;
        [SerializeField] private Transform _lookAt;
        [SerializeField, Min(0.01f)] private float _moveTime = 4f;
        [SerializeField, Range(10f, 100f)] private float _fieldOfView = 45f;
        [SerializeField, Min(0f)] private float _untilDistance;

        public Transform LookAt => _lookAt;
        public float FieldOfView => _fieldOfView;
        public float UntilDistance => _untilDistance;

        public Vector3 Position(float time) => Vector3.Lerp(_from.position, _to.position, Easing.Smooth(Mathf.Clamp01(time / _moveTime)));
    }

    public sealed class BossArrivalCutscene : CinematicBase
    {
        private enum Stage
        {
            Walk = 0,
            Turn = 1,
            Open = 2,
            Hold = 3,
        }

        [SerializeField] private BossMechControl _boss;
        [SerializeField] private CinemachineCamera _camera;
        [SerializeField] private Transform _spawn;
        [SerializeField] private Transform[] _path;
        [SerializeField] private BossArrivalShot[] _shots;
        [SerializeField] private BossSmashable[] _smashables;
        [SerializeField] private BossHeroStep _heroStep = new();
        [SerializeField, Min(0f)] private float _heroZoom = 7f;

        [Header("Timing")]
        [SerializeField, Min(1f)] private float _maxDuration = 45f;
        [SerializeField, Min(0f)] private float _arriveDistance = 0.6f;
        [SerializeField, Range(0f, 45f)] private float _faceTolerance = 4f;
        [SerializeField, Min(0f)] private float _holdTime = 1.2f;

        [Header("Framing")]
        [SerializeField, Min(0f)] private float _bossLookHeight = 3.3f;
        [SerializeField, Range(10f, 100f)] private float _povFieldOfView = 58f;
        [SerializeField, Min(0f)] private float _lookSharpness = 6f;

        [SerializeField] private CinematicSettings _settings = new(0.35f, 0.5f);
        [SerializeField] private SubtitleCue[] _subtitles = Array.Empty<SubtitleCue>();

        private FirstPersonController _player;
        private Stage _stage;
        private int _waypoint;
        private int _shot;
        private float _shotTime;
        private float _holdTimer;
        private float _travelled;
        private Vector3 _lastPosition;
        private Vector3 _lookPoint;
        private bool _isComplete;
        private bool _wasPov;

        public override CinematicSettings Settings => _settings;
        public override SubtitleCue[] Subtitles => _subtitles;
        protected override float Duration => _maxDuration;

        public void Play(FirstPersonController player)
        {
            if (!TryBegin())
            {
                return;
            }

            _player = player;
            _player.enabled = false;
            _stage = Stage.Walk;
            _waypoint = 0;
            _shot = 0;
            _shotTime = 0f;
            _holdTimer = 0f;
            _travelled = 0f;
            _isComplete = false;
            _wasPov = false;

            _boss.gameObject.SetActive(true);
            _boss.Warp(_spawn.position, _spawn.rotation);
            _boss.SetObstaclesIgnored(true);
            _heroStep.Begin(_boss);
            _lastPosition = _boss.transform.position;
            _lookPoint = LookTarget();
            Frame(0f, true);
            _camera.gameObject.SetActive(true);
            PlayClock();
        }

        private void Update()
        {
            if (!IsPlaying || PauseController.IsPaused)
            {
                return;
            }

            float deltaTime = Time.deltaTime;
            Vector3 position = _boss.transform.position;
            _travelled += Vector3.Distance(position, _lastPosition);
            _lastPosition = position;

            _heroStep.Tick();
            Direct(deltaTime);
            Frame(deltaTime, false);
            if (_isComplete)
            {
                _director.Stop();
                return;
            }

            StopAtEnd();
        }

        private void Direct(float deltaTime)
        {
            switch (_stage)
            {
                case Stage.Walk:
                    Vector3 offset = _path[_waypoint].position - _boss.transform.position;
                    offset.y = 0f;
                    if (offset.magnitude > _arriveDistance)
                    {
                        _boss.Move(offset.normalized);
                        break;
                    }

                    _waypoint++;
                    if (_waypoint >= _path.Length)
                    {
                        _boss.Stop();
                        _boss.Roar();
                        _stage = Stage.Turn;
                    }

                    break;
                case Stage.Turn:
                    Vector3 toPlayer = _player.transform.position - _boss.transform.position;
                    _boss.Face(toPlayer);
                    if (!_boss.IsMoving && _boss.FacingError(toPlayer) < _faceTolerance)
                    {
                        _boss.ClearFacing();
                        _boss.OpenCockpit();
                        _stage = Stage.Open;
                    }

                    break;
                case Stage.Open:
                    if (_boss.IsCockpitOpen)
                    {
                        _stage = Stage.Hold;
                    }

                    break;
                case Stage.Hold:
                    _holdTimer += deltaTime;
                    _isComplete = _holdTimer >= _holdTime;
                    break;
            }
        }

        private void Frame(float deltaTime, bool isSnap)
        {
            bool isPov = _stage >= Stage.Open;
            if (!isPov && _shot < _shots.Length - 1 && _travelled >= _shots[_shot].UntilDistance)
            {
                _shot++;
                _shotTime = 0f;
                isSnap = true;
            }

            _shotTime += deltaTime;
            Vector3 target = LookTarget();
            Vector3 position;
            float fieldOfView;
            if (isPov)
            {
                position = _player.Head.position;
                fieldOfView = _povFieldOfView;
            }
            else
            {
                BossArrivalShot shot = _shots[_shot];
                position = shot.Position(_shotTime);
                fieldOfView = shot.FieldOfView;
                if (shot.LookAt != null)
                {
                    target = shot.LookAt.position;
                }
            }

            bool isCut = isSnap || isPov != _wasPov;
            _wasPov = isPov;
            _lookPoint = isCut ? target : Vector3.Lerp(_lookPoint, target, 1f - Mathf.Exp(-_lookSharpness * deltaTime));
            _camera.Lens.FieldOfView = fieldOfView - _heroZoom * _heroStep.Slowness;
            _camera.transform.SetPositionAndRotation(position, Quaternion.LookRotation(_lookPoint - position));
        }

        private Vector3 LookTarget() => _boss.transform.position + Vector3.up * _bossLookHeight;

        protected override void OnStopped()
        {
            _heroStep.End();
            Transform end = _path[_path.Length - 1];
            Vector3 toPlayer = _player.transform.position - end.position;
            toPlayer.y = 0f;
            if (!_isComplete)
            {
                _boss.Warp(end.position, Quaternion.LookRotation(toPlayer));
                foreach (BossSmashable smashable in _smashables)
                {
                    smashable.Clear();
                }

                _boss.OpenCockpit();
            }

            _boss.Stop();
            _boss.ClearFacing();
            _boss.SetObstaclesIgnored(false);
            _camera.gameObject.SetActive(false);
            _player.Teleport(_player.transform.position, Quaternion.LookRotation(-toPlayer));
            _player.enabled = true;
        }
    }
}
