using System.Collections.Generic;
using UnityEngine;

namespace Services
{
    public static class PrefabPool
    {
        private static readonly Dictionary<GameObject, Stack<GameObject>> Free = new();
        private static readonly Dictionary<GameObject, Stack<GameObject>> Homes = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            Free.Clear();
            Homes.Clear();
        }

        public static T Take<T>(T prefab, Vector3 position, Quaternion rotation) where T : Component =>
            Take(prefab.gameObject, position, rotation).GetComponent<T>();

        public static GameObject Take(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            Stack<GameObject> free = FreeOf(prefab);
            while (free.Count > 0)
            {
                GameObject pooled = free.Pop();
                if (pooled == null)
                {
                    continue;
                }

                pooled.transform.SetPositionAndRotation(position, rotation);
                pooled.SetActive(true);
                return pooled;
            }

            return Create(prefab, position, rotation, free);
        }

        public static void Warm(GameObject prefab, int count)
        {
            Stack<GameObject> free = FreeOf(prefab);
            for (int i = free.Count; i < count; i++)
            {
                GameObject created = Create(prefab, prefab.transform.position, prefab.transform.rotation, free);
                created.SetActive(false);
                free.Push(created);
            }
        }

        public static void Release(GameObject instance)
        {
            if (!Homes.TryGetValue(instance, out Stack<GameObject> free))
            {
                Object.Destroy(instance);
                return;
            }

            if (instance.activeSelf)
            {
                instance.SetActive(false);
                free.Push(instance);
            }
        }

        private static Stack<GameObject> FreeOf(GameObject prefab)
        {
            if (!Free.TryGetValue(prefab, out Stack<GameObject> free))
            {
                free = new Stack<GameObject>();
                Free.Add(prefab, free);
            }

            return free;
        }

        private static GameObject Create(GameObject prefab, Vector3 position, Quaternion rotation, Stack<GameObject> free)
        {
            GameObject created = Object.Instantiate(prefab, position, rotation);
            Homes.Add(created, free);
            return created;
        }
    }
}
