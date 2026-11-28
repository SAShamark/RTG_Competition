using System.Collections.Generic;
using Gameplay.Entities.Interactive;
using UnityEngine;

namespace Gameplay.Entities.Characters.Boss
{
    internal static class BossPhysics
    {
        private const int MaxHits = 24;

        private static readonly RaycastHit[] Hits = new RaycastHit[MaxHits];

        public static bool Raycast(Vector3 origin, Vector3 direction, float distance, LayerMask mask, bool isStaticOnly, out RaycastHit nearest)
        {
            int count = Physics.RaycastNonAlloc(origin, direction, Hits, distance, mask, QueryTriggerInteraction.Ignore);
            return Nearest(count, isStaticOnly, out nearest);
        }

        public static bool SphereCast(Vector3 origin, float radius, Vector3 direction, float distance, LayerMask mask, bool isStaticOnly, out RaycastHit nearest)
        {
            int count = Physics.SphereCastNonAlloc(origin, radius, direction, Hits, distance, mask, QueryTriggerInteraction.Ignore);
            return Nearest(count, isStaticOnly, out nearest);
        }

        private static bool Nearest(int count, bool isStaticOnly, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            bool hasHit = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                if (hit.distance >= best)
                {
                    continue;
                }

                if (IsFireBlocker(hit.collider))
                {
                    continue;
                }

                if (isStaticOnly && BossSmashable.IsIntact(hit.collider))
                {
                    continue;
                }

                Rigidbody body = hit.rigidbody;
                if (isStaticOnly && body != null && !body.isKinematic)
                {
                    continue;
                }

                best = hit.distance;
                nearest = hit;
                hasHit = true;
            }

            return hasHit;
        }

        private static bool IsFireBlocker(Collider collider)
        {
            IReadOnlyList<FireSource> fires = FireSource.Active;
            for (int i = fires.Count - 1; i >= 0; i--)
            {
                if (fires[i].Blocker == collider)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
