using UnityEngine;

namespace Services
{
    public sealed class PooledLifetime : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float _lifetime = 4f;

        private float _age;

        private void OnEnable() => _age = 0f;

        private void Update()
        {
            _age += Time.deltaTime;
            if (_age >= _lifetime)
            {
                PrefabPool.Release(gameObject);
            }
        }
    }
}
