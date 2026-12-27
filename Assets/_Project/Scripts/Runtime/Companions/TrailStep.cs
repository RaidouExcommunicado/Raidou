using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Companions
{
    public enum Travel { Walk, Sneak, Air, Climb, Hang, Swing }

    /// <summary>One place on the player's route, and how they got there.</summary>
    public struct TrailStep
    {
        private Vector3 place;
        private Platform platform;

        public Travel Kind;
        public float Time;
        public float Facing;
        public SwingRope Rope;
        /// <summary>True where the player could only pass with help, so it cannot be copied.</summary>
        public bool NeedsHand;
        /// <summary>False on floors that give way, where nobody should wait.</summary>
        public bool IsSteady;

        public bool IsOnFoot => Kind == Travel.Walk || Kind == Travel.Sneak;

        /// <summary>Where it is now. Places on a moving platform move along with it.</summary>
        public Vector3 Position => platform != null ? platform.transform.TransformPoint(place) : place;

        public void SetPlace(Vector3 position, Platform on)
        {
            platform = on;
            place = on != null ? on.transform.InverseTransformPoint(position) : position;
        }
    }
}
