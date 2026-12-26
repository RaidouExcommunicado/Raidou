using Raidou.Core;
using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>
    /// A security camera from Gabe's parents. It turns to keep the player in view, and sweeps the room when they are far away.
    /// It only watches: it does not alert enemies.
    /// </summary>
    public class WatchingCamera : MonoBehaviour
    {
        [Tooltip("The part that turns. Its blue arrow is the way it looks.")]
        [SerializeField] private Transform head;
        [SerializeField] private float range = 55f;
        [Tooltip("Degrees per second.")]
        [SerializeField] private float turnSpeed = 40f;
        [Tooltip("How far it sweeps to each side when nobody is near, in degrees.")]
        [SerializeField] private float sweepAngle = 35f;
        [Tooltip("The part of the player it aims at, above their feet.")]
        [SerializeField] private float targetHeight = 4f;

        private Transform target;
        private Quaternion rest;
        private float seed;

        private void Start()
        {
            GameObject player = GameObject.FindGameObjectWithTag(GameTags.Player);
            target = player != null ? player.transform : null;
            rest = head.localRotation;
            seed = transform.position.x;
        }

        private void Update()
        {
            Quaternion goal;
            Vector3 toTarget = target != null ? target.position + Vector3.up * targetHeight - head.position : Vector3.zero;

            if (target != null && toTarget.sqrMagnitude < range * range)
            {
                goal = Quaternion.LookRotation(toTarget);
            }
            else
            {
                float sweep = Mathf.Sin(Time.time * 0.5f + seed) * sweepAngle;
                goal = head.parent.rotation * Quaternion.Euler(0f, sweep, 0f) * rest;
            }

            head.rotation = Quaternion.RotateTowards(head.rotation, goal, turnSpeed * Time.deltaTime);
        }
    }
}
