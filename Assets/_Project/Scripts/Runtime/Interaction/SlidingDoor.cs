using Raidou.Core;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>A door or shutter that slides between closed, where it is placed in the scene, and open.</summary>
    public class SlidingDoor : MonoBehaviour
    {
        private const float NoiseInterval = 0.5f;

        [SerializeField] private Vector3 openOffset = Vector3.up * 14f;
        [SerializeField] private float openTime = 3f;
        [SerializeField] private float closeTime = 0.3f;
        [SerializeField] private bool startsOpen;
        [Tooltip("How far open the door stops when it closes partway, leaving a gap to slide under.")]
        [Range(0f, 1f)]
        [SerializeField] private float gapOpenness = 0.25f;

        [Header("Sound")]
        [SerializeField] private AudioClip openSound;
        [SerializeField] private AudioClip closeSound;
        [Tooltip("How far away enemies hear the door while it opens. 0 is silent.")]
        [SerializeField] private float noiseRadius;

        private Vector3 closedPosition;
        private float openness;
        private float target;
        private float speed;
        private float nextNoise;

        public bool IsClosed => openness <= 0f;
        public bool IsOpen => openness >= 1f;

        private void Awake()
        {
            closedPosition = transform.localPosition;
            openness = target = startsOpen ? 1f : 0f;
            Place();
        }

        private void Update()
        {
            if (Mathf.Approximately(openness, target))
            {
                return;
            }

            bool isOpening = target > openness;
            openness = Mathf.MoveTowards(openness, target, speed * Time.deltaTime);
            Place();

            if (isOpening && noiseRadius > 0f && Time.time >= nextNoise)
            {
                nextNoise = Time.time + NoiseInterval;
                Noise.Make(transform.position, noiseRadius);
            }

            if (IsClosed)
            {
                Sound.Play(closeSound, transform.position);
            }
        }

        public void Open()
        {
            Sound.Play(openSound, transform.position);
            MoveTo(1f, openTime);
        }

        public void Close()
        {
            MoveTo(0f, closeTime);
        }

        /// <summary>Comes down slowly and stops just above the floor.</summary>
        public void CloseToGap()
        {
            Sound.Play(openSound, transform.position);
            MoveTo(gapOpenness, openTime);
        }

        private void MoveTo(float newTarget, float time)
        {
            target = newTarget;
            speed = 1f / Mathf.Max(0.01f, time);
        }

        private void Place()
        {
            transform.localPosition = closedPosition + openOffset * openness;
        }
    }
}
