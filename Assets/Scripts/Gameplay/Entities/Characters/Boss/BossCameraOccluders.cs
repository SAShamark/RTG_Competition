using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossCameraOccluders
    {
        [SerializeField] private Renderer[] _occluders = Array.Empty<Renderer>();
        [SerializeField, Min(0f)] private float _padding = 0.6f;

        private readonly HashSet<Renderer> _hidden = new();
        private readonly List<Renderer> _released = new();

        public void Tick(Vector3 camera, Vector3 target)
        {
            Vector3 toTarget = target - camera;
            float length = toTarget.magnitude;
            Ray ray = new(camera, toTarget / length);
            for (int i = 0; i < _occluders.Length; i++)
            {
                Renderer occluder = _occluders[i];
                Bounds bounds = occluder.bounds;
                bounds.Expand(_padding);
                bool isBlocking = bounds.Contains(camera) || (bounds.IntersectRay(ray, out float distance) && distance < length);
                if (isBlocking && _hidden.Add(occluder))
                {
                    occluder.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
                }
                else if (!isBlocking && _hidden.Remove(occluder))
                {
                    occluder.shadowCastingMode = ShadowCastingMode.On;
                }
            }
        }

        public void Clear()
        {
            _released.AddRange(_hidden);
            for (int i = 0; i < _released.Count; i++)
            {
                _released[i].shadowCastingMode = ShadowCastingMode.On;
            }

            _released.Clear();
            _hidden.Clear();
        }
    }
}
