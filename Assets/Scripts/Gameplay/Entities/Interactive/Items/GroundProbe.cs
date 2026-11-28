using UnityEngine;

namespace Gameplay.Entities.Interactive.Items
{
    public static class GroundProbe
    {
        private const int MaxHits = 12;

        private static readonly RaycastHit[] Hits = new RaycastHit[MaxHits];

        // An impact effect looks for the ground while the projectile that spawned it is still there, so anything that moves or cannot hold a splat is seen through.
        public static bool TryFind(Vector3 from, float distance, LayerMask mask, out RaycastHit ground)
        {
            int count = Physics.RaycastNonAlloc(from, Vector3.down, Hits, distance, mask, QueryTriggerInteraction.Ignore);
            ground = default;
            bool isFound = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Hits[i];
                if (hit.collider.attachedRigidbody == null && SurfaceSplat.CanStickTo(hit.collider) && (!isFound || hit.distance < ground.distance))
                {
                    ground = hit;
                    isFound = true;
                }
            }

            return isFound;
        }
    }
}
