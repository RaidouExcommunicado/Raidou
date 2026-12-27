using System.Collections.Generic;
using UnityEngine;

namespace Raidou.Companions
{
    /// <summary>Something the companion points at when the player calls them while they are close. Shows where to look, not what to do.</summary>
    public class PointOfInterest : MonoBehaviour
    {
        private static readonly List<PointOfInterest> Points = new List<PointOfInterest>();

        [Tooltip("How far away the player can be.")]
        [SerializeField] private float radius = 35f;

        private void OnEnable()
        {
            Points.Add(this);
        }

        private void OnDisable()
        {
            Points.Remove(this);
        }

        public static bool TryFindNearest(Vector3 position, out Vector3 place)
        {
            place = default;
            float nearest = float.MaxValue;
            foreach (PointOfInterest point in Points)
            {
                float distance = Vector3.Distance(position, point.transform.position);
                if (distance < point.radius && distance < nearest)
                {
                    nearest = distance;
                    place = point.transform.position;
                }
            }

            return nearest < float.MaxValue;
        }
    }
}
