using System;
using System.Collections.Generic;
using Services.Audio;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossFootstepLogic
    {
        [SerializeField] private Transform _root;
        [SerializeField] private Transform _container;
        [SerializeField] private ParticleSystem[] _dust;
        [SerializeField] private DecalProjector[] _dents;
        [SerializeField] private CinemachineImpulseSource _impulse;
        [SerializeField] private SoundType _sound = SoundType.BossStep;
        [SerializeField, Min(0f)] private float _impulseForce = 0.2f;
        [SerializeField, Min(0f)] private float _dentOffset = 0.05f;
        [SerializeField, Min(0.01f)] private float _dentFadeIn = 0.08f;
        [SerializeField, Min(0f)] private float _dentLifetime = 12f;
        [SerializeField, Min(0.01f)] private float _dentFadeOut = 4f;
        [SerializeField, Min(0f)] private float _bodyReach = 2.3f;

        private BossLegIkLogic _legs;
        private float[] _ages;
        private int _next;

        public void Init(BossLegIkLogic legs)
        {
            _legs = legs;
            _legs.FootPlanted += HandleFootPlanted;
            _container.SetParent(null, true);
            _ages = new float[_dents.Length];
            for (int i = 0; i < _dents.Length; i++)
            {
                _ages[i] = _dentLifetime;
                _dents[i].gameObject.SetActive(false);
            }
        }

        public void Dispose()
        {
            _legs.FootPlanted -= HandleFootPlanted;
            if (_container != null)
            {
                UnityEngine.Object.Destroy(_container.gameObject);
            }
        }

        public void Tick(float deltaTime)
        {
            for (int i = 0; i < _dents.Length; i++)
            {
                if (_ages[i] >= _dentLifetime)
                {
                    continue;
                }

                _ages[i] += deltaTime;
                float appear = Mathf.Clamp01(_ages[i] / _dentFadeIn);
                float vanish = Mathf.Clamp01((_dentLifetime - _ages[i]) / _dentFadeOut);
                _dents[i].fadeFactor = Mathf.Min(appear, vanish);
                if (_ages[i] >= _dentLifetime)
                {
                    _dents[i].gameObject.SetActive(false);
                }
            }

            Smash();
        }

        private void Smash()
        {
            Vector3 centre = _root.position;
            IReadOnlyList<BossSmashable> targets = BossSmashable.Active;
            for (int i = targets.Count - 1; i >= 0; i--)
            {
                BossSmashable target = targets[i];
                if (target.IsSmashed)
                {
                    continue;
                }

                for (int leg = 0; leg < _legs.Count; leg++)
                {
                    target.Touch(_legs.FootPosition(leg), centre, 0f);
                }

                if (target.BreaksOnBody)
                {
                    target.Touch(centre, centre, _bodyReach);
                }
            }
        }

        private void HandleFootPlanted(int leg, Vector3 point, Vector3 normal)
        {
            ParticleSystem dust = _dust[leg];
            dust.transform.SetPositionAndRotation(point, Quaternion.FromToRotation(Vector3.up, normal));
            dust.Play(true);

            Vector3 along = Vector3.ProjectOnPlane(point - _root.position, normal);
            DecalProjector dent = _dents[_next];
            dent.transform.SetPositionAndRotation(point + normal * _dentOffset, Quaternion.LookRotation(-normal, along));
            dent.fadeFactor = 0f;
            dent.gameObject.SetActive(true);
            _ages[_next] = 0f;
            _next = (_next + 1) % _dents.Length;

            IReadOnlyList<BossCrushable> crushables = BossCrushable.Active;
            for (int i = 0; i < crushables.Count; i++)
            {
                crushables[i].Stomp(point);
            }

            _impulse.GenerateImpulseAt(point, Vector3.down * _impulseForce);
            if (AudioService.Instance != null)
            {
                AudioService.Instance.PlayAt(_sound, point);
            }
        }
    }
}
