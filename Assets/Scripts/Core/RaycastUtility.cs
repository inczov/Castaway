using UnityEngine;

namespace Castaway.Core
{
    /// <summary>
    /// Shared raycast helper that skips the shooter's own colliders, so cursor
    /// targeting never hits the player capsule first.
    /// </summary>
    public static class RaycastUtility
    {
        private static readonly RaycastHit[] Buffer = new RaycastHit[64];

        public static bool TryGetClosestHit(Ray ray, float maxDistance, GameObject ignoreRoot, out RaycastHit closest)
        {
            closest = default(RaycastHit);
            int count = Physics.RaycastNonAlloc(ray, Buffer, maxDistance, ~0, QueryTriggerInteraction.Collide);
            float bestDistance = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = Buffer[i];
                if (hit.collider == null)
                {
                    continue;
                }
                if (ignoreRoot != null && hit.collider.transform.IsChildOf(ignoreRoot.transform))
                {
                    continue;
                }
                if (hit.distance < bestDistance)
                {
                    bestDistance = hit.distance;
                    closest = hit;
                    found = true;
                }
            }
            return found;
        }
    }
}
