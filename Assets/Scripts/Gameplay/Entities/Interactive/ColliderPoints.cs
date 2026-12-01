using UnityEngine;

namespace Gameplay.Entities.Interactive
{
    public static class ColliderPoints
    {
        // Collider.ClosestPoint only supports primitives and convex meshes: a concave mesh (buildings, cars) falls back
        // to its bounds instead of returning the query point with a warning
        public static Vector3 Nearest(this Collider collider, Vector3 point) =>
            collider is MeshCollider { convex: false } ? collider.ClosestPointOnBounds(point) : collider.ClosestPoint(point);
    }
}
