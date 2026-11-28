using System;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossPilotSeatLogic
    {
        [Header("Hands")]
        [SerializeField] private Transform[] _arms;
        [SerializeField] private Vector3 _restOffset = new(0f, -0.2f, -0.3f);
        [SerializeField] private float _restPitch = 30f;

        [Header("Monitor")]
        [SerializeField] private Transform _monitor;
        [SerializeField] private Vector3 _stowedPosition = new(0f, 0.75f, 0.45f);
        [SerializeField] private Vector3 _stowedEuler = new(-90f, 0f, 0f);
        [SerializeField] private Camera _monitorCamera;

        private Vector3[] _gripPositions;
        private Quaternion[] _gripRotations;
        private Vector3 _deployedPosition;
        private Quaternion _deployedRotation;

        public void Init()
        {
            _gripPositions = new Vector3[_arms.Length];
            _gripRotations = new Quaternion[_arms.Length];
            for (int i = 0; i < _arms.Length; i++)
            {
                _gripPositions[i] = _arms[i].localPosition;
                _gripRotations[i] = _arms[i].localRotation;
            }

            _deployedPosition = _monitor.localPosition;
            _deployedRotation = _monitor.localRotation;
            Set(0f, 0f);
        }

        public void Set(float grip, float monitor)
        {
            Quaternion rest = Quaternion.Euler(_restPitch, 0f, 0f);
            for (int i = 0; i < _arms.Length; i++)
            {
                Transform arm = _arms[i];
                arm.gameObject.SetActive(grip > 0f);
                arm.SetLocalPositionAndRotation(
                    _gripPositions[i] + _restOffset * (1f - grip),
                    Quaternion.SlerpUnclamped(rest * _gripRotations[i], _gripRotations[i], grip));
            }

            _monitor.SetLocalPositionAndRotation(
                Vector3.LerpUnclamped(_stowedPosition, _deployedPosition, monitor),
                Quaternion.SlerpUnclamped(Quaternion.Euler(_stowedEuler), _deployedRotation, monitor));
            _monitorCamera.enabled = monitor > 0f;
        }
    }
}
