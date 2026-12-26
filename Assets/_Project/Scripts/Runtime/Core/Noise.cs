using System;
using UnityEngine;

namespace Raidou.Core
{
    /// <summary>A sound that enemies can hear.</summary>
    public readonly struct NoiseInfo
    {
        public NoiseInfo(Vector3 position, float radius, Vector3? thrownFrom)
        {
            Position = position;
            Radius = radius;
            ThrownFrom = thrownFrom;
        }

        public Vector3 Position { get; }
        /// <summary>How far the sound carries.</summary>
        public float Radius { get; }
        /// <summary>Where the object that made the sound was thrown from, if someone threw it.</summary>
        public Vector3? ThrownFrom { get; }
    }

    /// <summary>Lets objects make sounds that enemies can hear, without either knowing about the other.</summary>
    public static class Noise
    {
        public static event Action<NoiseInfo> Heard;

        public static void Make(Vector3 position, float radius, Vector3? thrownFrom = null)
        {
            Heard?.Invoke(new NoiseInfo(position, radius, thrownFrom));
        }
    }
}
