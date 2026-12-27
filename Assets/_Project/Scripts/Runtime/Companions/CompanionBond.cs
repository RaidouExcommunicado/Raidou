using UnityEngine;

namespace Raidou.Companions
{
    /// <summary>Remembers whether the two children have found each other, across retries and levels.</summary>
    public static class CompanionBond
    {
        public static bool HasMet { get; private set; }

        public static void Remember()
        {
            HasMet = true;
        }

        /// <summary>Forgets it, for a new game.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Clear()
        {
            HasMet = false;
        }
    }
}
