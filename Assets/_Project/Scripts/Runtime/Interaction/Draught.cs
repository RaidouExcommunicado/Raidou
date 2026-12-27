using System;
using Raidou.Core;
using Raidou.Player;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>
    /// A draught that keeps breathing in and out along the red arrow. It swings ropes and carries whoever is in the air.
    /// Somebody with both feet on the floor hardly feels it.
    /// </summary>
    [RequireComponent(typeof(BoxCollider))]
    [DefaultExecutionOrder(-70)]
    public class Draught : MonoBehaviour
    {
        [Tooltip("Seconds of breathing in, along the arrow.")]
        [SerializeField] private float inTime = 2.2f;
        [Tooltip("Seconds of breathing out, against the arrow.")]
        [SerializeField] private float outTime = 2.2f;
        [Tooltip("Seconds of calm between breaths.")]
        [SerializeField] private float calmTime = 1.1f;
        [Tooltip("How hard it pushes ropes, in units per second squared.")]
        [SerializeField] private float ropeStrength = 14f;
        [Tooltip("How fast it carries somebody in the air, in units per second.")]
        [SerializeField] private float airSpeed = 4f;
        [Tooltip("How fast it pushes somebody on the floor.")]
        [SerializeField] private float floorSpeed = 0.8f;
        [SerializeField] private AudioClip inSound;
        [SerializeField] private AudioClip outSound;
        [Tooltip("Dust that flies with it. Its speed follows the breath.")]
        [SerializeField] private ParticleSystem dust;
        [SerializeField] private float dustSpeed = 22f;

        private BoxCollider area;
        private PlayerController player;
        private float clock;
        private int breath;

        /// <summary>How hard it blows, from -1 (out) to 1 (in).</summary>
        public float Strength { get; private set; }

        private void Awake()
        {
            area = GetComponent<BoxCollider>();
        }

        private void Start()
        {
            player = GameObject.FindGameObjectWithTag(GameTags.Player).GetComponent<PlayerController>();
        }

        private void Update()
        {
            Breathe();
            MoveDust();
            foreach (SwingRope rope in SwingRope.All)
            {
                if (area.bounds.Contains(rope.Top))
                {
                    rope.Blow(Strength * ropeStrength * Vector3.Dot(transform.right, rope.Axis));
                }
            }

            if (area.bounds.Contains(player.transform.position) && !player.IsHoldingOn)
            {
                player.Drift(transform.right * (Strength * (player.IsGrounded ? floorSpeed : airSpeed)));
            }
        }

        private void Breathe()
        {
            clock = Mathf.Repeat(clock + Time.deltaTime, inTime + outTime + calmTime * 2f);
            int now = clock < inTime ? 1 : clock < inTime + calmTime ? 0 : clock < inTime + calmTime + outTime ? -1 : 0;
            if (now != breath)
            {
                breath = now;
                AudioClip sound = now > 0 ? inSound : now < 0 ? outSound : null;
                if (sound != null && (player.transform.position - transform.position).sqrMagnitude < 150f * 150f)
                {
                    Sound.Play(sound, transform.position, 0.8f);
                }
            }

            float progress = now > 0 ? clock / inTime : (clock - inTime - calmTime) / outTime;
            float swell = Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Clamp01(progress))); // The sine of pi comes out just below zero.
            Strength = now * Mathf.Pow(swell, 0.6f);
        }

        private void MoveDust()
        {
            if (dust == null)
            {
                return;
            }

            ParticleSystem.VelocityOverLifetimeModule velocity = dust.velocityOverLifetime;
            velocity.x = new ParticleSystem.MinMaxCurve(Strength * dustSpeed * 0.7f, Strength * dustSpeed);
            velocity.y = velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f); // Unity wants all three to be ranges.
            ParticleSystem.EmissionModule emission = dust.emission;
            emission.rateOverTime = 6f + Math.Abs(Strength) * 60f;
        }
    }
}
