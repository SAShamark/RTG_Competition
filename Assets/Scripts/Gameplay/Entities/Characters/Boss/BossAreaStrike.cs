using System.Collections.Generic;
using Gameplay.Entities.Interactive;
using Services;
using Services.Audio;
using Unity.Cinemachine;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossAreaStrike : MonoBehaviour
    {
        private const int MaxPushed = 32;
        private const int FlatProbes = 4;
        private const float FullTurn = 360f;
        private const float Instant = 1f;
        private const int MaxSpent = 24;

        private static readonly Collider[] Pushed = new Collider[MaxPushed];
        private static readonly List<FireSource> Spawned = new();
        private static readonly List<FireSource> Spent = new();
        private static readonly List<BossAreaStrike> Hot = new();
        private static readonly List<BossAreaStrike> Live = new();

        [Header("Blast")]
        [SerializeField] private bool _strikesOnStart;
        [SerializeField] private ParticleSystem _burst;
        [SerializeField] private ParticleSystem _airBurst;
        [SerializeField, Min(0.001f)] private float _burstFuse = 0.02f;
        [SerializeField, Min(0f)] private float _blastRadius = 4f;
        [SerializeField, Min(0f)] private float _pushForce = 7f;
        [SerializeField, Min(0f)] private float _pushLift = 0.6f;
        [SerializeField, Min(0f)] private float _firePower = 0.5f;
        [SerializeField, Min(0f)] private float _dousePower;
        [SerializeField] private GameObject _majorSpawn;
        [SerializeField, Min(1)] private int _strikesPerMajor = 4;
        [SerializeField] private GameObject _minorSpawn;
        [SerializeField] private LayerMask _mask = ~0;

        [Header("Surface")]
        [SerializeField] private BossScorch _scorch;
        [SerializeField, Min(0f)] private float _scorchStandOff = 0.6f;
        [SerializeField] private Transform _flatEffect;
        [SerializeField] private Transform _upright;
        [SerializeField, Min(0f)] private float _flatRadius = 2f;
        [SerializeField, Min(0.01f)] private float _flatTolerance = 0.3f;
        [SerializeField, Min(0f)] private float _flatLift = 0.03f;
        [SerializeField, Min(0f)] private float _groundSearch = 3.5f;
        [SerializeField, Range(0f, 1f)] private float _floorDot = 0.7f;
        [SerializeField, Range(0f, 1f)] private float _levelDot = 0.95f;

        [Header("Fire left behind")]
        [SerializeField] private FireSource _firePrefab;
        [SerializeField, Min(1)] private int _strikesPerFire = 1;
        [SerializeField, Min(0f)] private float _fireSpacing = 1.6f;
        [SerializeField, Range(0f, 1f)] private float _fireStart = 0.2f;
        [SerializeField, Min(0f)] private float _fireGrowth = 0.15f;
        [SerializeField, Min(0f)] private float _fireScale = 1f;
        [SerializeField, Min(1)] private int _maxFires = 16;
        [SerializeField, Min(0f)] private float _wallStandOff = 0.35f;
        [SerializeField] private bool _firesBlock;
        [SerializeField, Min(0)] private int _spreadFires;
        [SerializeField, Min(0f)] private float _spreadRadius = 2.2f;
        [SerializeField, Min(0.01f)] private float _spreadInterval = 1.6f;
        [SerializeField, Min(0f)] private float _spreadProbe = 1.2f;
        [SerializeField] private BossBlazeFlame[] _flames = System.Array.Empty<BossBlazeFlame>();
        [SerializeField, Min(0.01f)] private float _blazeFade = 5f;
        [SerializeField, Min(0f)] private float _flameSpacing = 2.4f;
        [SerializeField, Min(0f)] private float _flameFillDelay = 2.5f;
        [SerializeField, Min(0.01f)] private float _flameFillInterval = 0.4f;

        [Header("Put out by water")]
        [SerializeField] private GameObject[] _embers = System.Array.Empty<GameObject>();
        [SerializeField] private ParticleSystem[] _smoke = System.Array.Empty<ParticleSystem>();
        [SerializeField, Min(0.01f)] private float _quenchTime = 1.2f;
        [SerializeField, Min(0f)] private float _burnOutGrace = 3f;

        [Header("Feedback")]
        [SerializeField] private CinemachineImpulseSource _impulse;
        [SerializeField, Min(0f)] private float _impulseForce = 0.6f;
        [SerializeField] private SoundType _impactSound = SoundType.BossMeteorImpact;
        [SerializeField, Min(0f)] private float _lifetime = 10f;

        private readonly List<FireSource> _fires = new();
        private Vector3 _lastPoint;
        private Vector3 _lastNormal;
        private float _age;
        private int _strikes;
        private int _spread;
        private float _spreadTwist;
        private float _burning;
        private float _sinceFill;
        private float _soaked;
        private bool _isCold;
        private bool _hasStarted;
        private Vector3 _flatPosition;
        private Quaternion _flatRotation;

        public static void Soak(Vector3 point, float radius, float deltaTime)
        {
            for (int i = Hot.Count - 1; i >= 0; i--)
            {
                BossAreaStrike strike = Hot[i];
                if ((strike._lastPoint - point).sqrMagnitude > radius * radius)
                {
                    continue;
                }

                strike._soaked += deltaTime;
                if (strike._soaked >= strike._quenchTime)
                {
                    strike.Cool();
                }
            }
        }

        private void Awake()
        {
            if (_flatEffect != null)
            {
                _flatEffect.GetLocalPositionAndRotation(out _flatPosition, out _flatRotation);
            }
        }

        private void OnEnable()
        {
            Live.Add(this);
            Hot.Add(this);
            if (_hasStarted)
            {
                Restore();
                Begin();
            }
        }

        private void OnDisable()
        {
            Live.Remove(this);
            Hot.Remove(this);
        }

        private void Start()
        {
            _hasStarted = true;
            Begin();
        }

        private void Restore()
        {
            _fires.Clear();
            _age = 0f;
            _burning = 0f;
            _strikes = 0;
            _spread = 0;
            _soaked = 0f;
            _sinceFill = 0f;
            _isCold = false;
            foreach (BossBlazeFlame flame in _flames)
            {
                flame.Drop();
            }

            foreach (GameObject ember in _embers)
            {
                ember.SetActive(true);
            }

            if (_flatEffect != null)
            {
                _flatEffect.SetLocalPositionAndRotation(_flatPosition, _flatRotation);
                _flatEffect.gameObject.SetActive(true);
            }
        }

        private void Begin()
        {
            if (!_strikesOnStart)
            {
                return;
            }

            PlaceFlatEffect();
            if (_upright != null)
            {
                _upright.rotation = Quaternion.identity;
            }

            _spreadTwist = Random.value * FullTurn;
            Strike(transform.position, transform.up);
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            _age += deltaTime;
            for (int i = _fires.Count - 1; i >= 0; i--)
            {
                if (_fires[i] == null)
                {
                    _fires.RemoveAt(i);
                }
            }

            for (int i = 0; i < _fires.Count; i++)
            {
                _fires[i].Grow(_fireGrowth * deltaTime);
            }

            if (!_isCold && !IsAnyBurning() && _fires.Count > 0 && _age > _burnOutGrace)
            {
                Cool();
            }

            if (_strikes > 0)
            {
                _burning += deltaTime;
            }

            // every big flame follows the fire it stands on, then sinks back into it at the end of the zone's life
            float fade = _isCold ? 0f : Mathf.Clamp01((_lifetime - _age) / _blazeFade);
            foreach (BossBlazeFlame flame in _flames)
            {
                flame.Tick(deltaTime, fade);
            }

            _sinceFill += deltaTime;
            if (!_isCold && _burning >= _flameFillDelay && _sinceFill >= _flameFillInterval)
            {
                _sinceFill = 0f;
                FillFlame();
            }

            while (!_isCold && _strikes > 0 && _spread < _spreadFires && _age >= _spreadInterval * (_spread + 1))
            {
                _spread++;
                SpreadFire();
            }

            if (_age >= _lifetime)
            {
                PrefabPool.Release(gameObject);
            }
        }

        public void Strike(Vector3 point, Vector3 normal)
        {
            _lastPoint = point;
            _lastNormal = normal;
            Push(point);
            Burn(point);
            Break(point);
            if (_strikes % _strikesPerFire == 0)
            {
                Ignite(point, normal);
            }

            GameObject spawn = _strikes % _strikesPerMajor == 0 ? _majorSpawn : _minorSpawn;
            if (spawn != null)
            {
                PrefabPool.Take(spawn, point, Quaternion.FromToRotation(Vector3.up, normal));
            }

            _strikes++;
            ParticleSystem burst = normal.y >= _floorDot && IsLevel(point, normal) ? _burst : _airBurst;
            if (burst != null)
            {
                var emit = new ParticleSystem.EmitParams
                {
                    position = burst.transform.InverseTransformPoint(point),
                    startLifetime = _burstFuse,
                };
                burst.Emit(emit, 1);
            }

            if (_scorch != null)
            {
                PrefabPool.Take(_scorch, point + normal * _scorchStandOff, Quaternion.LookRotation(-normal));
            }

            _impulse.GenerateImpulseAt(point, -normal * _impulseForce);
            if (AudioService.Instance != null)
            {
                AudioService.Instance.PlayAt(_impactSound, point);
            }
        }

        // the flat lava sheet only suits an even surface: on an uneven hit it moves to the ground below or stays hidden
        private void PlaceFlatEffect()
        {
            if (_flatEffect == null || IsFlat(transform.position, transform.up))
            {
                return;
            }

            Vector3 origin = transform.position + transform.up * _flatTolerance;
            if (BossPhysics.Raycast(origin, Vector3.down, _groundSearch, _mask, true, out RaycastHit ground)
                && ground.normal.y >= _floorDot && IsFlat(ground.point, ground.normal))
            {
                _flatEffect.SetPositionAndRotation(
                    ground.point + ground.normal * _flatLift,
                    Quaternion.FromToRotation(Vector3.up, ground.normal));
                return;
            }

            _flatEffect.gameObject.SetActive(false);
        }

        // the ground quads of a burst lie in the zone's plane: a hit on a kerb, a car roof or a slope gets the burst without them
        private bool IsLevel(Vector3 point, Vector3 normal)
        {
            Vector3 up = transform.up;
            return Vector3.Dot(normal, up) >= _levelDot && Mathf.Abs(Vector3.Dot(point - transform.position, up)) <= _flatTolerance;
        }

        private bool IsFlat(Vector3 point, Vector3 normal)
        {
            Quaternion frame = Quaternion.FromToRotation(Vector3.up, normal);
            for (int i = 0; i < FlatProbes; i++)
            {
                Vector3 offset = frame * (Quaternion.Euler(0f, FullTurn * i / FlatProbes, 0f) * Vector3.forward * _flatRadius);
                Vector3 origin = point + offset + normal * _flatTolerance;
                if (!BossPhysics.Raycast(origin, -normal, _flatTolerance * 2f, _mask, true, out _))
                {
                    return false;
                }
            }

            return true;
        }

        private void Cool()
        {
            _isCold = true;
            Hot.Remove(this);
            foreach (GameObject ember in _embers)
            {
                ember.SetActive(false);
            }

            foreach (ParticleSystem smoke in _smoke)
            {
                smoke.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        private bool IsAnyBurning()
        {
            for (int i = 0; i < _fires.Count; i++)
            {
                if (!_fires[i].IsOut)
                {
                    return true;
                }
            }

            return false;
        }

        // a big flame only rises where a fire really burns, and not right next to another big flame
        private void Kindle(FireSource fire)
        {
            BossBlazeFlame free = null;
            float spacing = _flameSpacing * _flameSpacing;
            foreach (BossBlazeFlame flame in _flames)
            {
                if (flame.Fire == null)
                {
                    free ??= flame;
                    continue;
                }

                if (flame.Fire == fire || (flame.transform.position - fire.transform.position).sqrMagnitude < spacing)
                {
                    return;
                }
            }

            if (free != null)
            {
                free.Catch(fire);
            }
        }

        // flames left without a fire after the volley go to the fires that stand farthest from the other big flames
        private void FillFlame()
        {
            BossBlazeFlame free = null;
            foreach (BossBlazeFlame flame in _flames)
            {
                if (flame.Fire == null)
                {
                    free = flame;
                    break;
                }
            }

            if (free == null)
            {
                return;
            }

            FireSource farthest = null;
            float best = 0f;
            for (int i = 0; i < _fires.Count; i++)
            {
                FireSource fire = _fires[i];
                float gap = fire.IsOut ? 0f : FlameGap(fire);
                if (gap > best)
                {
                    best = gap;
                    farthest = fire;
                }
            }

            if (farthest != null)
            {
                free.Catch(farthest);
            }
        }

        private float FlameGap(FireSource fire)
        {
            float gap = float.MaxValue;
            foreach (BossBlazeFlame flame in _flames)
            {
                if (flame.Fire != null)
                {
                    gap = Mathf.Min(gap, (flame.transform.position - fire.transform.position).sqrMagnitude);
                }
            }

            return gap;
        }

        private void SpreadFire()
        {
            Quaternion frame = Quaternion.FromToRotation(Vector3.up, _lastNormal);
            Vector3 around = Quaternion.Euler(0f, _spreadTwist + FullTurn * _spread / _spreadFires, 0f) * Vector3.forward * _spreadRadius;
            Vector3 origin = _lastPoint + frame * around + _lastNormal * _spreadProbe;
            if (BossPhysics.Raycast(origin, -_lastNormal, _spreadProbe * 2f, _mask, true, out RaycastHit hit))
            {
                Ignite(hit.point, hit.normal);
            }
        }

        private void Push(Vector3 point)
        {
            int count = Physics.OverlapSphereNonAlloc(point, _blastRadius, Pushed, _mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Rigidbody body = Pushed[i].attachedRigidbody;
                if (body != null && !body.isKinematic)
                {
                    body.AddExplosionForce(_pushForce, point, _blastRadius, _pushLift, ForceMode.VelocityChange);
                }
            }
        }

        private void Burn(Vector3 point)
        {
            IReadOnlyList<FireSource> fires = FireSource.Active;
            float reach = _blastRadius * _blastRadius;
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                if ((fires[i].transform.position - point).sqrMagnitude > reach)
                {
                    continue;
                }

                fires[i].Grow(_firePower);
                fires[i].Extinguish(_dousePower, Instant);
            }
        }

        private void Break(Vector3 point)
        {
            IReadOnlyList<BossSmashable> targets = BossSmashable.Active;
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                targets[i].Touch(point, point, _blastRadius);
            }
        }

        private void Ignite(Vector3 point, Vector3 normal)
        {
            if (_firePrefab == null)
            {
                return;
            }

            Vector3 position = normal.y >= _floorDot ? point : point + normal * _wallStandOff;
            FireSource burning = BurningAt(position);
            if (burning != null)
            {
                if (!_fires.Contains(burning))
                {
                    _fires.Add(burning);
                }

                Kindle(burning);
                return;
            }

            Retire();
            FireSource fire = PrefabPool.Take(_firePrefab, position, Quaternion.identity);
            fire.transform.localScale = _firePrefab.transform.localScale * _fireScale;
            fire.SetBlocking(_firesBlock);
            fire.Rekindle(_fireStart, point, normal);
            Spawned.Add(fire);
            _fires.Add(fire);
            Kindle(fire);
        }

        // burnt-out fires keep their scorch for a while: only the oldest ones beyond the cap go back to the pool
        private void Retire()
        {
            for (int i = Spawned.Count - 1; i >= 0; i--)
            {
                FireSource fire = Spawned[i];
                if (fire == null)
                {
                    Spawned.RemoveAt(i);
                }
                else if (fire.IsOut)
                {
                    Spawned.RemoveAt(i);
                    Spent.Add(fire);
                }
            }

            while (Spawned.Count >= _maxFires)
            {
                Recycle(Spawned[0]);
                Spawned.RemoveAt(0);
            }

            while (Spent.Count > MaxSpent)
            {
                if (Spent[0] != null)
                {
                    Recycle(Spent[0]);
                }

                Spent.RemoveAt(0);
            }
        }

        private static void Recycle(FireSource fire)
        {
            foreach (BossAreaStrike strike in Live)
            {
                strike._fires.Remove(fire);
                foreach (BossBlazeFlame flame in strike._flames)
                {
                    if (flame.Fire == fire)
                    {
                        flame.Drop();
                    }
                }
            }

            PrefabPool.Release(fire.gameObject);
        }

        private FireSource BurningAt(Vector3 position)
        {
            IReadOnlyList<FireSource> fires = FireSource.Active;
            float spacing = _fireSpacing * _fireSpacing;
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                if (!fires[i].IsOut && (fires[i].transform.position - position).sqrMagnitude < spacing)
                {
                    return fires[i];
                }
            }

            return null;
        }
    }
}
