using System;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossLeg
    {
        [SerializeField] private Transform _hip;
        [SerializeField] private Transform _thigh;
        [SerializeField] private Transform _shin;
        [SerializeField] private Transform _foot;
        [SerializeField] private Transform _pistonCylinder;
        [SerializeField] private Transform _pistonRod;

        public Transform Hip => _hip;
        public Transform Thigh => _thigh;
        public Transform Shin => _shin;
        public Transform Foot => _foot;
        public Transform PistonCylinder => _pistonCylinder;
        public Transform PistonRod => _pistonRod;
    }
}
