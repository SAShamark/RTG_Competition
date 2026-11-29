using System;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossMechControl : MonoBehaviour
    {
        [SerializeField] private Animator _animator;
        [SerializeField] private BossMode _startMode = BossMode.Fire;
        [SerializeField, Min(0f)] private float _modeSwitchTime = 3f;
        [SerializeField] private BossLocomotionLogic _locomotion = new();
        [SerializeField] private BossLegIkLogic _legs = new();
        [SerializeField] private BossWeaponLogic _weapons = new();
        [SerializeField] private BossModeVisualLogic _modeVisual = new();
        [SerializeField] private BossCockpitLogic _cockpit = new();
        [SerializeField] private BossBodyPhysicsLogic _physics = new();
        [SerializeField] private BossFootstepLogic _footsteps = new();
        [SerializeField] private BossAudioLogic _audio = new();
        [SerializeField] private BossMissileLogic _missiles = new();
        [SerializeField] private BossPilotSeatLogic _seat = new();
        [SerializeField] private BossTransformLogic _transformation = new();
        [SerializeField] private BossHoseLogic _hose = new();
        [SerializeField] private BossPoolWarmup _pools = new();
        [SerializeField] private BossThermalLogic _thermal = new();
        [SerializeField] private BossJumpLogic _jump = new();

        private Vector3 _aim;
        private bool _hasAim;
        private bool _isTriggerHeld;
        private float _sinceModeSwitch;

        public BossMode Mode { get; private set; }
        public bool IsCockpitOpen => _cockpit.IsOpen;
        public bool IsCockpitBusy => _cockpit.IsBusy;
        public bool IsMoving => _locomotion.IsMoving;
        public bool IsBlocked => _locomotion.IsBlocked;
        public bool IsJumping => _jump.IsActive;
        public float MissileReload => _missiles.ReloadProgress;
        public float MissileReloadLeft => _missiles.ReloadLeft;
        public bool CanFire => _weapons.IsReady && !_cockpit.IsBusy && !_thermal.IsLocked(BossMode.Fire);
        public float ThermalLevel => _thermal.Level(Mode);
        public bool IsThermalLocked => _thermal.IsLocked(Mode);
        public float ModeSwitchProgress => _modeSwitchTime > 0f ? Mathf.Clamp01(_sinceModeSwitch / _modeSwitchTime) : 1f;
        public Transform Seat => _cockpit.Seat;
        public Vector3 LadderFoot => _cockpit.LadderFoot;
        public Vector3 LadderTop => _cockpit.LadderTop;
        public BossLegIkLogic Legs => _legs;

        public event Action<BossMode> ModeChanged;
        public event Action<int> Fired;
        public event Action CockpitOpened;
        public event Action CockpitClosed;

        private void Awake()
        {
            Mode = _startMode;
            _sinceModeSwitch = _modeSwitchTime;
            _legs.Init(transform);
            _locomotion.Init(transform, _animator, _legs);
            _weapons.Init(transform, _animator);
            _modeVisual.Init(Mode);
            _cockpit.Init(transform, _animator);
            _physics.Init();
            _footsteps.Init(_legs);
            _audio.Init(transform);
            _seat.Init();
            _hose.Init(transform);
            _transformation.Init(transform, _animator, Mode);
            _jump.Init(transform, _animator);
            _missiles.HatchesRequested += _cockpit.SetHatches;
            _cockpit.Opened += HandleCockpitOpened;
            _cockpit.Closed += HandleCockpitClosed;
            _thermal.Locked += _audio.PlayModeSwitch;
        }

        private void Start() => _pools.Warm();

        private void OnDestroy()
        {
            _cockpit.Opened -= HandleCockpitOpened;
            _cockpit.Closed -= HandleCockpitClosed;
            _thermal.Locked -= _audio.PlayModeSwitch;
            _modeVisual.Dispose();
            _physics.Dispose();
            _footsteps.Dispose();
            _audio.Dispose();
            _hose.Dispose();
            _missiles.HatchesRequested -= _cockpit.SetHatches;
        }

        public void Move(Vector3 direction) => _locomotion.SetInput(direction);

        public void Stop() => _locomotion.SetInput(Vector3.zero);

        public void Face(Vector3 direction) => _locomotion.SetFacing(direction);

        public void ClearFacing() => _locomotion.SetFacing(Vector3.zero);

        public float FacingError(Vector3 direction) => _locomotion.FacingError(direction);

        public void Warp(Vector3 position, Quaternion rotation) => _locomotion.Warp(position, rotation);

        public void SetObstaclesIgnored(bool isIgnored) => _locomotion.IgnoresObstacles = isIgnored;

        public void AimAt(Vector3 point)
        {
            _aim = point;
            _hasAim = true;
            _weapons.SetTarget(point);
        }

        public void ClearAim()
        {
            _hasAim = false;
            _weapons.ClearTarget();
        }

        public void SetTrigger(bool isHeld) => _isTriggerHeld = isHeld;

        public void SetMode(BossMode mode)
        {
            if (mode == Mode)
            {
                return;
            }

            Mode = mode;
            _sinceModeSwitch = 0f;
            _modeVisual.SetMode(mode);
            _transformation.Play(mode);
            _audio.PlayModeSwitch();
            ModeChanged?.Invoke(mode);
        }

        public bool TrySwitchMode()
        {
            if (ModeSwitchProgress < 1f)
            {
                return false;
            }

            SetMode(Mode == BossMode.Fire ? BossMode.Water : BossMode.Fire);
            return true;
        }

        public bool TryFire()
        {
            if (!CanFire)
            {
                return false;
            }

            int gun = _weapons.Fire(Mode);
            _thermal.AddShot();
            _audio.PlayShot(Mode, _weapons.MuzzlePosition(gun));
            Fired?.Invoke(gun);
            return true;
        }

        public void OpenCockpit() => SetCockpit(true);

        public void CloseCockpit() => SetCockpit(false);

        public void Roar() => _audio.PlayHorn();

        public bool TryJump() => !_cockpit.IsBusy && _jump.TryStart();

        public void SetStrafing(bool isStrafing) => _locomotion.IsStrafing = isStrafing;

        public bool TryLaunchMissiles(Vector3 target, Vector3 normal) => !_cockpit.IsBusy && _missiles.TryLaunch(target, normal, Mode);

        public void SetMissileHatches(bool isOpen) => _cockpit.SetHatches(isOpen);

        public void SetPilotView(float grip, float monitor) => _seat.Set(grip, monitor);

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _sinceModeSwitch += deltaTime;
            _cockpit.Tick();
            _jump.Tick(deltaTime);
            _locomotion.Elevation = _jump.Elevation;
            _legs.Elevation = _jump.Elevation;
            _locomotion.IsLocked = _cockpit.IsBusy;
            _locomotion.Tick(deltaTime);
            _weapons.Tick(deltaTime);
            _thermal.Tick(deltaTime, Time.time);
            _modeVisual.SetStrain(_thermal.Level(Mode));
            _modeVisual.Tick(deltaTime, Time.time);
            _footsteps.Tick(deltaTime);
            _audio.Tick(_locomotion.Speed, deltaTime);
            _missiles.Tick(deltaTime);
            bool isShooting = _isTriggerHeld && !_cockpit.IsBusy;
            if (isShooting && Mode == BossMode.Fire)
            {
                TryFire();
            }

            bool isSpraying = isShooting && Mode == BossMode.Water && !_thermal.IsLocked(BossMode.Water);
            _hose.Tick(isSpraying, _hasAim, _aim, deltaTime);
            if (isSpraying)
            {
                _thermal.AddSpray(deltaTime);
            }
        }

        private void FixedUpdate() => _physics.FixedTick();

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            _weapons.LateTick(deltaTime, Mode);
            _legs.Tick(deltaTime);
            _cockpit.LateTick();
        }

        private void SetCockpit(bool isOpen)
        {
            if (_cockpit.IsRequested != isOpen)
            {
                _audio.PlayCockpit(isOpen);
            }

            _cockpit.SetOpen(isOpen);
        }

        private void HandleCockpitOpened() => CockpitOpened?.Invoke();

        private void HandleCockpitClosed() => CockpitClosed?.Invoke();
    }
}
