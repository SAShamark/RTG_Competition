using System;
using System.Collections.Generic;
using Services;
using Services.Audio;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    public sealed class BossCrushable : MonoBehaviour
    {
        private const float NoiseMid = 0.5f;
        private const int BoxCorners = 8;

        private static readonly List<BossCrushable> ActiveList = new();

        [SerializeField] private MeshFilter[] _filters = Array.Empty<MeshFilter>();
        [SerializeField] private MeshCollider[] _colliders = Array.Empty<MeshCollider>();
        [SerializeField] private ParticleSystem[] _bursts = Array.Empty<ParticleSystem>();

        [Header("Contact")]
        [SerializeField, Min(0f)] private float _radius = 1.1f;
        [SerializeField, Min(0.01f)] private float _falloff = 1.2f;

        [Header("Shape")]
        [SerializeField, Range(0f, 1f)] private float _squash = 0.35f;
        [SerializeField, Range(0f, 1f)] private float _crumple = 0.22f;
        [SerializeField, Min(0f)] private float _noiseScale = 2.4f;
        [SerializeField, Min(0f)] private float _bulge = 0.07f;
        [SerializeField, Min(0.01f)] private float _crushTime = 0.12f;

        [Header("Feedback")]
        [SerializeField] private SoundType _sound = SoundType.BossSmash;
        [SerializeField, Min(0f)] private float _soundInterval = 0.4f;

        private Mesh[] _meshes;
        private Vector3[][] _rest;
        private Vector3[][] _shaped;
        private float[][] _from;
        private float[][] _target;
        private Matrix4x4[] _fromRoot;
        private Bounds _bounds;
        private float _progress = 1f;
        private float _lastSound = float.MinValue;
        private bool _isPrepared;
        private bool _isShaping;
        private int[] _colliderMeshes;

        public static IReadOnlyList<BossCrushable> Active => ActiveList;

        private void Awake() => _bounds = MeasureBounds();

        private void OnEnable() => ActiveList.Add(this);

        private void OnDisable() => ActiveList.Remove(this);

        private void OnDestroy()
        {
            if (!_isPrepared)
            {
                return;
            }

            foreach (Mesh mesh in _meshes)
            {
                Destroy(mesh);
            }
        }

        private void Update()
        {
            if (!_isShaping)
            {
                return;
            }

            _progress = Mathf.Min(1f, _progress + Time.deltaTime / _crushTime);
            Shape(Easing.OutCubic(_progress));
            if (_progress < 1f)
            {
                return;
            }

            _isShaping = false;
            RebuildColliders();
        }

        public void Stomp(Vector3 point)
        {
            Vector3 centre = transform.InverseTransformPoint(point);
            float scale = transform.lossyScale.x;
            float radius = _radius / scale;
            float reach = radius + _falloff / scale;

            Vector3 nearest = _bounds.ClosestPoint(new Vector3(centre.x, _bounds.center.y, centre.z));
            if (PlanarDistance(nearest, centre) > reach)
            {
                return;
            }

            Prepare();
            float blend = Easing.OutCubic(_progress);
            bool isDeeper = false;
            for (int i = 0; i < _rest.Length; i++)
            {
                Vector3[] rest = _rest[i];
                float[] from = _from[i];
                float[] target = _target[i];
                for (int v = 0; v < rest.Length; v++)
                {
                    from[v] = Mathf.Lerp(from[v], target[v], blend);
                    float weight = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(radius, reach, PlanarDistance(rest[v], centre)));
                    if (weight > target[v])
                    {
                        target[v] = weight;
                        isDeeper = true;
                    }
                }
            }

            if (!isDeeper && !_isShaping)
            {
                return;
            }

            _progress = 0f;
            _isShaping = true;
            if (isDeeper)
            {
                React(point);
            }
        }

        private void Prepare()
        {
            if (_isPrepared)
            {
                return;
            }

            _isPrepared = true;
            int count = _filters.Length;
            var sources = new Mesh[count];
            _meshes = new Mesh[count];
            _rest = new Vector3[count][];
            _shaped = new Vector3[count][];
            _from = new float[count][];
            _target = new float[count][];
            _fromRoot = new Matrix4x4[count];
            Matrix4x4 toLocal = transform.worldToLocalMatrix;
            for (int i = 0; i < count; i++)
            {
                MeshFilter filter = _filters[i];
                sources[i] = filter.sharedMesh;
                _meshes[i] = filter.mesh;
                _meshes[i].MarkDynamic();

                Matrix4x4 toRoot = toLocal * filter.transform.localToWorldMatrix;
                _fromRoot[i] = toRoot.inverse;
                Vector3[] vertices = _meshes[i].vertices;
                for (int v = 0; v < vertices.Length; v++)
                {
                    vertices[v] = toRoot.MultiplyPoint3x4(vertices[v]);
                }

                _rest[i] = vertices;
                _shaped[i] = new Vector3[vertices.Length];
                _from[i] = new float[vertices.Length];
                _target[i] = new float[vertices.Length];
            }

            _colliderMeshes = new int[_colliders.Length];
            for (int i = 0; i < _colliders.Length; i++)
            {
                _colliderMeshes[i] = Array.IndexOf(sources, _colliders[i].sharedMesh);
            }
        }

        private void Shape(float blend)
        {
            float bottom = _bounds.min.y;
            Vector3 middle = _bounds.center;
            float noiseStep = _noiseScale * transform.lossyScale.x;
            for (int i = 0; i < _rest.Length; i++)
            {
                Vector3[] rest = _rest[i];
                Vector3[] shaped = _shaped[i];
                float[] from = _from[i];
                float[] target = _target[i];
                Matrix4x4 fromRoot = _fromRoot[i];
                for (int v = 0; v < rest.Length; v++)
                {
                    Vector3 position = rest[v];
                    float amount = Mathf.Lerp(from[v], target[v], blend);

                    // the noise depends only on the rest position, so vertices split by a hard edge stay together
                    float noise = Mathf.PerlinNoise(position.x * noiseStep, position.z * noiseStep) - NoiseMid;
                    float height = Mathf.Lerp(1f, _squash + noise * _crumple, amount);
                    float spread = 1f + _bulge * amount;
                    position.x = middle.x + (position.x - middle.x) * spread;
                    position.z = middle.z + (position.z - middle.z) * spread;
                    position.y = bottom + (position.y - bottom) * height;
                    shaped[v] = fromRoot.MultiplyPoint3x4(position);
                }

                Mesh mesh = _meshes[i];
                mesh.vertices = shaped;
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
            }
        }

        private void RebuildColliders()
        {
            for (int i = 0; i < _colliders.Length; i++)
            {
                _colliders[i].sharedMesh = null;
                _colliders[i].sharedMesh = _meshes[_colliderMeshes[i]];
            }
        }

        private void React(Vector3 point)
        {
            foreach (ParticleSystem burst in _bursts)
            {
                burst.transform.position = point;
                burst.Play(true);
            }

            float time = Time.unscaledTime;
            if (time - _lastSound >= _soundInterval && AudioService.Instance != null)
            {
                _lastSound = time;
                AudioService.Instance.PlayAt(_sound, point);
            }
        }

        private Bounds MeasureBounds()
        {
            Matrix4x4 toLocal = transform.worldToLocalMatrix;
            var bounds = new Bounds();
            bool isEmpty = true;
            foreach (MeshFilter filter in _filters)
            {
                Bounds box = filter.sharedMesh.bounds;
                Matrix4x4 toRoot = toLocal * filter.transform.localToWorldMatrix;
                for (int corner = 0; corner < BoxCorners; corner++)
                {
                    var sign = new Vector3((corner & 1) == 0 ? -1f : 1f, (corner & 2) == 0 ? -1f : 1f, (corner & 4) == 0 ? -1f : 1f);
                    Vector3 point = toRoot.MultiplyPoint3x4(box.center + Vector3.Scale(box.extents, sign));
                    if (isEmpty)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        isEmpty = false;
                    }
                    else
                    {
                        bounds.Encapsulate(point);
                    }
                }
            }

            return bounds;
        }

        private static float PlanarDistance(Vector3 a, Vector3 b)
        {
            float x = a.x - b.x;
            float z = a.z - b.z;
            return Mathf.Sqrt(x * x + z * z);
        }
    }
}
