using System.Collections.Generic;
using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>Something that wants to catch the player.</summary>
    public interface IHunter
    {
        /// <summary>True while it is after the player.</summary>
        bool IsHunting { get; }
        Vector3 Position { get; }
    }

    /// <summary>How much danger the player is in. Sets the heartbeat and the look on the player's face.</summary>
    public static class Threat
    {
        private static readonly List<IHunter> Hunters = new List<IHunter>();

        public static void Add(IHunter hunter)
        {
            Hunters.Add(hunter);
        }

        public static void Remove(IHunter hunter)
        {
            Hunters.Remove(hunter);
        }

        /// <summary>Finds the closest hunter that is not further away than this.</summary>
        public static bool TryFindNearest(Vector3 position, float distance, out Vector3 place)
        {
            place = default;
            bool isFound = false;
            foreach (IHunter hunter in Hunters)
            {
                float away = Vector3.Distance(hunter.Position, position);
                if (away < distance)
                {
                    distance = away;
                    place = hunter.Position;
                    isFound = true;
                }
            }

            return isFound;
        }

        /// <summary>How much danger the hunters are to someone standing here, from 0 to 1. Those after the player count double.</summary>
        public static float Measure(Vector3 position, float distance)
        {
            float highest = 0f;
            foreach (IHunter hunter in Hunters)
            {
                float closeness = 1f - Vector3.Distance(hunter.Position, position) / distance;
                highest = Mathf.Max(highest, hunter.IsHunting ? closeness * 1.5f : closeness * 0.7f);
            }

            return Mathf.Clamp01(highest);
        }
    }
}
