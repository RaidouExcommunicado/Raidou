using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>Vision-cone check shared by everything that can spot the player.</summary>
    public static class FieldOfView
    {
        /// <summary>
        /// Returns true when a target is within <paramref name="radius"/>, inside the cone of
        /// <paramref name="angle"/> degrees, and not hidden behind an obstruction.
        /// </summary>
        public static bool CanSeeTarget(Transform viewer, float radius, float angle, LayerMask targetMask, LayerMask obstructionMask)
        {
            Collider[] targets = Physics.OverlapSphere(viewer.position, radius, targetMask);
            if (targets.Length == 0)
            {
                return false;
            }

            Vector3 toTarget = targets[0].transform.position - viewer.position;
            Vector3 direction = toTarget.normalized;
            if (Vector3.Angle(viewer.forward, direction) >= angle / 2f)
            {
                return false;
            }

            return !Physics.Raycast(viewer.position, direction, toTarget.magnitude, obstructionMask);
        }
    }
}
