using System;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    [Serializable]
    public sealed class BossBodyPart
    {
        [SerializeField] private Transform _source;
        [SerializeField] private Rigidbody _proxy;

        public Transform Source => _source;
        public Rigidbody Proxy => _proxy;
    }

    [Serializable]
    public sealed class BossBodyPhysicsLogic
    {
        [SerializeField] private Transform _container;
        [SerializeField] private BossBodyPart[] _parts;

        public void Init()
        {
            _container.SetParent(null, true);
            for (int i = 0; i < _parts.Length; i++)
            {
                BossBodyPart part = _parts[i];
                part.Proxy.transform.SetPositionAndRotation(part.Source.position, part.Source.rotation);
            }
        }

        public void Dispose()
        {
            if (_container != null)
            {
                UnityEngine.Object.Destroy(_container.gameObject);
            }
        }

        public void FixedTick()
        {
            for (int i = 0; i < _parts.Length; i++)
            {
                BossBodyPart part = _parts[i];
                part.Proxy.MovePosition(part.Source.position);
                part.Proxy.MoveRotation(part.Source.rotation);
            }
        }
    }
}
