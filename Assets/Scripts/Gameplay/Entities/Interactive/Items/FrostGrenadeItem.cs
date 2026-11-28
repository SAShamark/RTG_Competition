using System;
using Services.Audio;
using UnityEngine;

namespace Gameplay.Entities.Interactive.Items
{
    public sealed class FrostGrenadeItem : MonoBehaviour
    {
        [Serializable]
        private struct GlowSlot
        {
            [SerializeField] private Renderer _renderer;
            [SerializeField, Min(0)] private int _materialIndex;

            public Renderer Renderer => _renderer;
            public int MaterialIndex => _materialIndex;
        }

        private const int MaxNearby = 16;

        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static readonly Collider[] Nearby = new Collider[MaxNearby];

        [SerializeField] private Rigidbody _body;

        [Header("Fuse")]
        [SerializeField, Min(0.1f)] private float _fuseDuration = 5f;
        [SerializeField] private FrostBlast _blast;
        [SerializeField] private SoundType _pinSound = SoundType.GrenadePin;

        [Header("Countdown")]
        [SerializeField] private SoundType _beepSound = SoundType.GrenadeBeep;
        [SerializeField] private SoundType _warningSound = SoundType.GrenadeWarning;
        [SerializeField, Min(0.02f)] private float _slowBeep = 0.85f;
        [SerializeField, Min(0.02f)] private float _fastBeep = 0.11f;
        [SerializeField, Min(0.1f)] private float _beepCurve = 1.6f;
        [SerializeField] private Vector2 _beepPitch = new(1f, 1.7f);
        [SerializeField, Min(0f)] private float _warningTime = 0.75f;
        [SerializeField, Min(0f)] private float _flashDecay = 9f;

        [Header("Pin & lever")]
        [SerializeField] private Transform _pin;
        [SerializeField] private Vector3 _pinPull = new(0.08f, 0f, 0f);
        [SerializeField, Min(0.01f)] private float _pinDuration = 0.35f;
        [SerializeField] private Transform _lever;
        [SerializeField] private Vector3 _leverOpenEuler = new(0f, 0f, -75f);
        [SerializeField, Min(0.01f)] private float _leverDuration = 0.2f;

        [Header("Glow")]
        [SerializeField] private GlowSlot[] _glow;
        [SerializeField, ColorUsage(false, true)] private Color _glowColor = new(0.15f, 0.85f, 1f);
        [SerializeField, ColorUsage(false, true)] private Color _hotColor = new(1f, 1f, 1f);
        [SerializeField, Min(0f)] private float _restGlow = 1.2f;
        [SerializeField, Min(0f)] private float _flashGlow = 14f;
        [SerializeField, Min(0f)] private float _warningGlow = 26f;
        [SerializeField] private Light _light;
        [SerializeField, Min(0f)] private float _restLight = 0.2f;
        [SerializeField, Min(0f)] private float _flashLight = 4f;
        [SerializeField, Min(0f)] private float _warningLight = 9f;
        [SerializeField] private Transform _pulseRoot;
        [SerializeField, Min(0f)] private float _pulseScale = 0.14f;
        [SerializeField, Min(0f)] private float _warningShake = 0.004f;

        [Header("Flight")]
        [SerializeField, Min(0f)] private float _spin = 9f;
        [SerializeField, Min(0f)] private float _glassBreakSpeed = 4f;
        [SerializeField, Min(0f)] private float _glassReach = 0.8f;
        [SerializeField, Range(0f, 1f)] private float _glassSpeedKeep = 0.85f;
        [SerializeField, Min(0f)] private float _glassPassTime = 0.12f;

        private MaterialPropertyBlock _block;
        private Vector3 _pinRest;
        private Quaternion _leverRest;
        private Vector3 _pulseRest;
        private Vector3 _velocity;
        private float _explodeTime;
        private float _nextBeep;
        private float _flash;
        private float _pinTime;
        private float _leverTime;
        private bool _isPinTaken;
        private bool _isWarning;
        private float _passTime;

        public bool IsArmed { get; private set; }
        public Transform Pin => _pin;
        public float FuseLeft => IsArmed ? Mathf.Clamp01((_explodeTime - Time.time) / _fuseDuration) : 1f;
        public float SecondsLeft => IsArmed ? Mathf.Max(0f, _explodeTime - Time.time) : 0f;
        public float Pulse => _isWarning ? 1f : _flash;
        public bool IsWarning => _isWarning;

        public event Action<FrostGrenadeItem> Exploded;

        public void Arm(Transform puller)
        {
            IsArmed = true;
            _explodeTime = Time.time + _fuseDuration;
            _nextBeep = Time.time;
            _pinTime = 0f;
            _light.enabled = true;
            if (puller != null)
            {
                _isPinTaken = true;
                _pin.SetParent(puller, true);
            }

            AudioService.Instance.Play(_pinSound);
        }

        public void Launch(Collider owner)
        {
            foreach (Collider itemCollider in GetComponentsInChildren<Collider>())
            {
                Physics.IgnoreCollision(itemCollider, owner, true);
            }

            _body.angularVelocity = UnityEngine.Random.insideUnitSphere * _spin;
            if (IsArmed)
            {
                _leverTime = 0f;
            }
        }

        // The holder calls this too: a hidden grenade does not get its own Update, yet its fuse keeps burning.
        public void CheckFuse()
        {
            if (IsArmed && Time.time >= _explodeTime)
            {
                Explode();
            }
        }

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
            _pinRest = _pin.localPosition;
            _leverRest = _lever.localRotation;
            _pulseRest = _pulseRoot.localPosition;
            _pinTime = _pinDuration;
            _leverTime = _leverDuration;
            _light.enabled = false;
        }

        private void OnDestroy()
        {
            if (_isPinTaken && _pin != null)
            {
                Destroy(_pin.gameObject);
            }
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            TickPin(deltaTime);
            TickLever(deltaTime);
            if (!IsArmed)
            {
                return;
            }

            TickCountdown(deltaTime);
            CheckFuse();
        }

        private void FixedUpdate()
        {
            if (!_body.isKinematic)
            {
                _velocity = _body.linearVelocity;
            }

            if (_passTime > 0f)
            {
                _passTime -= Time.fixedDeltaTime;
                if (_passTime <= 0f)
                {
                    _body.detectCollisions = true;
                }
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (_velocity.magnitude < _glassBreakSpeed)
            {
                return;
            }

            Collider hit = collision.collider;
            if (hit.GetComponentInParent<BreakableGlass>() == null && hit.GetComponentInParent<FramePiece>() == null)
            {
                return;
            }

            // The grenade usually meets a mullion first: the pane it guards is the nearest one around the contact.
            Vector3 point = collision.GetContact(0).point;
            int count = Physics.OverlapSphereNonAlloc(point, _glassReach, Nearby, ~0, QueryTriggerInteraction.Ignore);
            BreakableGlass nearest = null;
            float nearestSqr = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                BreakableGlass glass = Nearby[i].GetComponentInParent<BreakableGlass>();
                float distanceSqr = (Nearby[i].ClosestPoint(point) - point).sqrMagnitude;
                if (glass != null && distanceSqr < nearestSqr)
                {
                    nearest = glass;
                    nearestSqr = distanceSqr;
                }
            }

            if (nearest == null)
            {
                return;
            }

            // Loose shards and the broken frame would stop it in the opening, so it flies through untouched for a moment.
            nearest.Smash(point, _velocity.normalized, false);
            _body.linearVelocity = _velocity * _glassSpeedKeep;
            _body.detectCollisions = false;
            _passTime = _glassPassTime;
        }

        private void TickPin(float deltaTime)
        {
            if (_pinTime >= _pinDuration)
            {
                return;
            }

            _pinTime = Mathf.Min(_pinTime + deltaTime, _pinDuration);
            float progress = _pinTime / _pinDuration;
            if (!_isPinTaken)
            {
                _pin.localPosition = _pinRest + _pinPull * progress;
            }

            _pin.localScale = Vector3.one * (1f - progress * progress * progress);
        }

        private void TickLever(float deltaTime)
        {
            if (_leverTime >= _leverDuration)
            {
                return;
            }

            _leverTime = Mathf.Min(_leverTime + deltaTime, _leverDuration);
            _lever.localRotation = _leverRest * Quaternion.Euler(_leverOpenEuler * (_leverTime / _leverDuration));
        }

        private void TickCountdown(float deltaTime)
        {
            float left = _explodeTime - Time.time;
            float progress = 1f - Mathf.Clamp01(left / _fuseDuration);
            if (!_isWarning && left <= _warningTime)
            {
                _isWarning = true;
                AudioService.Instance.PlayAt(_warningSound, transform.position);
            }

            if (!_isWarning && Time.time >= _nextBeep)
            {
                // Beeps crowd together as the fuse runs out, so the rhythm alone tells how much time is left.
                _nextBeep = Time.time + Mathf.Lerp(_slowBeep, _fastBeep, Mathf.Pow(progress, _beepCurve));
                _flash = 1f;
                AudioService.Instance.PlayAt(_beepSound, transform.position, Mathf.Lerp(_beepPitch.x, _beepPitch.y, progress));
            }

            _flash = Mathf.Max(0f, _flash - _flashDecay * deltaTime);
            float warning = _isWarning ? 1f - Mathf.Clamp01(left / _warningTime) : 0f;
            float glow = _isWarning ? Mathf.Lerp(_flashGlow, _warningGlow, warning) : Mathf.Lerp(_restGlow, _flashGlow, _flash);
            Color color = Color.Lerp(_glowColor, _hotColor, _isWarning ? 0.5f + 0.5f * warning : 0f);
            _block.SetColor(EmissionId, color * glow);
            foreach (GlowSlot slot in _glow)
            {
                slot.Renderer.SetPropertyBlock(_block, slot.MaterialIndex);
            }

            _light.intensity = _isWarning ? Mathf.Lerp(_flashLight, _warningLight, warning) : Mathf.Lerp(_restLight, _flashLight, _flash);
            _pulseRoot.localScale = Vector3.one * (1f + _pulseScale * (_isWarning ? warning : _flash));
            _pulseRoot.localPosition = _pulseRest + UnityEngine.Random.insideUnitSphere * (_warningShake * warning);
        }

        private void Explode()
        {
            IsArmed = false;
            Instantiate(_blast, transform.position, Quaternion.identity);
            Exploded?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
