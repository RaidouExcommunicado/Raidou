using System;
using Raidou.Core;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>A handle the player can pull as often as they like. It springs back, unless something holds it.</summary>
    [RequireComponent(typeof(Collider))]
    public class PullHandle : MonoBehaviour, IPullable
    {
        [SerializeField] private Transform handle;
        [SerializeField] private Vector3 pulledRotation = new Vector3(110f, 0f, 0f);
        [SerializeField] private float pullTime = 0.18f;
        [Tooltip("Seconds before it can be pulled again.")]
        [SerializeField] private float cooldown = 0.45f;
        [SerializeField] private AudioClip sound;

        private Quaternion restRotation;
        private float travel;
        private float readyAt;

        /// <summary>Raised every time the player pulls it.</summary>
        public event Action Pulled;

        /// <summary>Keeps the handle in its pulled position.</summary>
        public bool IsHeld { get; set; }

        private void Awake()
        {
            restRotation = handle.localRotation;
        }

        private void Update()
        {
            float target = IsHeld || Time.time < readyAt - cooldown + pullTime ? 1f : 0f;
            if (!Mathf.Approximately(travel, target))
            {
                travel = Mathf.MoveTowards(travel, target, Time.deltaTime / pullTime);
                handle.localRotation = restRotation * Quaternion.Euler(pulledRotation * Mathf.SmoothStep(0f, 1f, travel));
            }
        }

        public void Pull()
        {
            if (Time.time < readyAt)
            {
                return;
            }

            readyAt = Time.time + cooldown;
            Sound.Play(sound, transform.position);
            Pulled?.Invoke();
        }
    }
}
