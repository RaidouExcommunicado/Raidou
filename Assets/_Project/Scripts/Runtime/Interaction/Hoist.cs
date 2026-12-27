using Raidou.Core;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>A platform that keeps moving between two places and waits a moment at each. It needs a <see cref="Platform"/> to carry the player.</summary>
    [DefaultExecutionOrder(-60)]
    [RequireComponent(typeof(Platform))]
    public class Hoist : MonoBehaviour
    {
        [Tooltip("Where the other end is, seen from where it is placed.")]
        [SerializeField] private Vector3 travel = Vector3.up * 20f;
        [Tooltip("Seconds for one way.")]
        [SerializeField] private float travelTime = 4f;
        [SerializeField] private float waitTime = 1.6f;
        [Tooltip("Where in its round it starts, from 0 to 1.")]
        [Range(0f, 1f)]
        [SerializeField] private float startAt;
        [SerializeField] private bool startsRunning = true;
        [SerializeField] private AudioClip moveSound;

        private Vector3 start;
        private float clock;
        private bool isRunning;
        private bool wasWaiting = true;

        private float RoundTime => (travelTime + waitTime) * 2f;

        private void Awake()
        {
            start = transform.localPosition;
            clock = startAt * RoundTime;
            isRunning = startsRunning;
            Place();
        }

        private void Update()
        {
            if (!isRunning)
            {
                return;
            }

            clock = Mathf.Repeat(clock + Time.deltaTime, RoundTime);
            bool isWaiting = Mathf.Repeat(clock, RoundTime * 0.5f) < waitTime;
            if (wasWaiting && !isWaiting)
            {
                Sound.Play(moveSound, transform.position, 0.8f);
            }

            wasWaiting = isWaiting;
            Place();
        }

        public void Run()
        {
            isRunning = true;
        }

        private void Place()
        {
            float half = RoundTime * 0.5f;
            float way = Mathf.SmoothStep(0f, 1f, (Mathf.Repeat(clock, half) - waitTime) / travelTime);
            transform.localPosition = start + travel * (clock < half ? way : 1f - way);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(transform.position, transform.position + travel);
        }
    }
}
