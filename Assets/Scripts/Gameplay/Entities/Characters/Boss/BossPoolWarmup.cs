using System;
using Services;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossPooledPrefab
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField, Min(0)] private int _count = 1;

        public void Warm() => PrefabPool.Warm(_prefab, _count);
    }

    [Serializable]
    public sealed class BossPoolWarmup
    {
        [SerializeField] private BossPooledPrefab[] _prefabs = Array.Empty<BossPooledPrefab>();

        public void Warm()
        {
            foreach (BossPooledPrefab prefab in _prefabs)
            {
                prefab.Warm();
            }
        }
    }
}
