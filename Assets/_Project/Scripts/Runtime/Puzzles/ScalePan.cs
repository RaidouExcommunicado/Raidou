using UnityEngine;

namespace Raidou.Puzzles
{
    /// <summary>One side of a balance scale. Weights that are let go above it take the nearest free place.</summary>
    public class ScalePan : MonoBehaviour
    {
        [Tooltip("What is bolted to this side.")]
        [SerializeField] private float fixedWeight;
        [SerializeField] private Transform[] seats;
        [Tooltip("The space around the tray, relative to it, in which a weight counts as put down. It reaches below, because the player lifts a weight onto a raised tray.")]
        [SerializeField] private Bounds reach = new Bounds(new Vector3(0f, 1.5f, -0.5f), new Vector3(10f, 9.5f, 8f));

        private Vector3 restPosition;

        public float FixedWeight => fixedWeight;

        private void Awake()
        {
            restPosition = transform.localPosition;
        }

        public void SetHeight(float offset)
        {
            transform.localPosition = restPosition + Vector3.up * offset;
        }

        public bool Reaches(Vector3 position)
        {
            return reach.Contains(position - transform.position);
        }

        public bool Holds(ScaleWeight weight)
        {
            return weight.Seat != null && weight.Seat.IsChildOf(transform);
        }

        /// <summary>Returns the free place nearest to a position, or null if the pan is full.</summary>
        public Transform FindSeat(Vector3 position, ScaleWeight[] weights)
        {
            Transform nearest = null;
            float nearestDistance = float.MaxValue;
            foreach (Transform seat in seats)
            {
                float distance = Mathf.Abs(seat.position.x - position.x);
                if (distance < nearestDistance && !System.Array.Exists(weights, w => w.Seat == seat))
                {
                    nearest = seat;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }
    }
}
