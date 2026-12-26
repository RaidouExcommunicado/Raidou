using Raidou.Core;
using UnityEngine;
using UnityEngine.Events;

namespace Raidou.Interaction
{
    /// <summary>A wall switch that works once and runs an event, such as opening a door.</summary>
    [RequireComponent(typeof(Collider))]
    public class EventSwitch : MonoBehaviour, IPullable
    {
        [SerializeField] private Transform handle;
        [SerializeField] private float pulledAngle = 110f;
        [SerializeField] private float pullTime = 0.2f;
        [SerializeField] private AudioClip sound;
        [Tooltip("How far away enemies hear the switch. 0 is silent.")]
        [SerializeField] private float noiseRadius;
        [SerializeField] private UnityEvent onPulled;

        private Quaternion startRotation;
        private float travel;

        public bool IsPulled { get; private set; }

        private void Awake()
        {
            startRotation = handle.localRotation;
        }

        private void Update()
        {
            if (IsPulled && travel < 1f)
            {
                travel = Mathf.Min(1f, travel + Time.deltaTime / pullTime);
                handle.localRotation = startRotation * Quaternion.Euler(pulledAngle * travel, 0f, 0f);
            }
        }

        public void Pull()
        {
            if (IsPulled)
            {
                return;
            }

            IsPulled = true;
            Sound.Play(sound, transform.position);
            if (noiseRadius > 0f)
            {
                Noise.Make(transform.position, noiseRadius);
            }

            onPulled.Invoke();
        }
    }
}
