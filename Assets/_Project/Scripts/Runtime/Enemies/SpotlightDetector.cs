using System.Collections;
using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>Sweeps a spotlight along a moving target and locks onto the player once they are seen.</summary>
    public class SpotlightDetector : MonoBehaviour
    {
        private const float CheckInterval = 0.2f;

        [Header("Field of view")]
        [SerializeField] private float radius;
        [Range(0, 360)]
        [SerializeField] private float angle;
        [SerializeField] private LayerMask targetMask;
        [SerializeField] private LayerMask obstructionMask;

        [Header("Targets")]
        [SerializeField] private Transform playerPos;
        [SerializeField] private Transform rotateTarget;

        public float Radius => radius;
        public float Angle => angle;
        public Transform Player => playerPos;
        public bool CanSeePlayer { get; private set; }

        private void Start()
        {
            FollowSweepTarget();
            StartCoroutine(DetectPlayerRoutine());
        }

        private IEnumerator DetectPlayerRoutine()
        {
            WaitForSeconds wait = new WaitForSeconds(CheckInterval);

            while (true)
            {
                yield return wait;
                DetectPlayer();
            }
        }

        private void DetectPlayer()
        {
            if (!CanSeePlayer)
            {
                FollowSweepTarget();
            }

            CanSeePlayer = FieldOfView.CanSeeTarget(transform, radius, angle, targetMask, obstructionMask);
            if (CanSeePlayer)
            {
                transform.LookAt(playerPos);
            }
        }

        private void FollowSweepTarget()
        {
            transform.LookAt(rotateTarget);
        }
    }
}
