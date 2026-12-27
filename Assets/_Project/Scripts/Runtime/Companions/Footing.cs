using UnityEngine;

namespace Raidou.Companions
{
    /// <summary>Checks where a small person can stand and walk, without needing a collider of their own.</summary>
    public static class Footing
    {
        private const float ChestHeight = 2.2f;
        private const float BodyRadius = 0.8f;
        private const float KneeHeight = 1.6f;
        private const float ProbeDepth = 3.5f;
        private const float ProbeSpacing = 1.2f;
        private const float MaxStep = 1.4f;
        private const float LongestWalk = 16f;
        private const float LongestDrop = 20f;

        // Players, water and interface are no floor.
        private const int FloorMask = ~((1 << 2) | (1 << 3) | (1 << 4) | (1 << 5));
        private const int WallMask = (1 << 6) | (1 << 7) | (1 << 8);

        /// <summary>Finds the floor just below or slightly above the feet.</summary>
        public static bool TryFindFloor(Vector3 feet, out RaycastHit floor)
        {
            return Physics.Raycast(feet + Vector3.up * KneeHeight, Vector3.down, out floor, KneeHeight + ProbeDepth, FloorMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Where someone in the air comes down, or the same place if there is no floor in reach.</summary>
        public static Vector3 FindLanding(Vector3 feet)
        {
            return Physics.Raycast(feet + Vector3.up * KneeHeight, Vector3.down, out RaycastHit floor, KneeHeight + LongestDrop, FloorMask, QueryTriggerInteraction.Ignore) ? floor.point : feet;
        }

        /// <summary>True if no wall or closed door stands between two places.</summary>
        public static bool IsOpen(Vector3 from, Vector3 to)
        {
            return !Physics.Linecast(from + Vector3.up * KneeHeight, to + Vector3.up * KneeHeight, WallMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>True if one can walk there in a straight line, on solid ground all the way.</summary>
        public static bool CanWalk(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float distance = way.magnitude;
            if (distance > LongestWalk || Mathf.Abs(way.y) > distance)
            {
                return false;
            }

            if (distance > 0.01f && Physics.SphereCast(from + Vector3.up * ChestHeight, BodyRadius, way / distance, out _, distance, WallMask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            int probes = Mathf.CeilToInt(distance / ProbeSpacing);
            float height = from.y;
            for (int i = 1; i <= probes; i++)
            {
                Vector3 place = Vector3.Lerp(from, to, (float)i / probes);
                place.y = height;
                if (!TryFindFloor(place, out RaycastHit floor) || Mathf.Abs(floor.point.y - height) > MaxStep)
                {
                    return false;
                }

                height = floor.point.y;
            }

            return Mathf.Abs(height - to.y) < MaxStep;
        }
    }
}
