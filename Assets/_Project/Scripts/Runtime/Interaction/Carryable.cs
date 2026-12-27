using Raidou.Core;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>A small object the player can carry and throw. A thrown one makes a noise that enemies investigate.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class Carryable : MonoBehaviour
    {
        private const float MinNoiseImpact = 6f;
        private const float LandingDust = 0.3f;
        private const float ThrowMemory = 2.5f;

        [Tooltip("How far away enemies hear a thrown object land.")]
        [SerializeField] private float noiseRadius = 80f;

        private Rigidbody body;
        private Collider shape;
        private Transform originalParent;
        private bool isThrown;
        private float thrownAt = float.NegativeInfinity;
        private Vector3 thrownFrom;

        public float Radius { get; private set; }
        public bool IsCarried { get; private set; }
        /// <summary>True for a moment after the player threw it.</summary>
        public bool WasJustThrown => Time.time < thrownAt + ThrowMemory;
        public float Speed => body.linearVelocity.magnitude;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            shape = GetComponent<Collider>();
            originalParent = transform.parent;
            Radius = shape.bounds.extents.x;
        }

        public void PickUp(Transform holder, Vector3 offset)
        {
            IsCarried = true;
            isThrown = false;
            thrownAt = float.NegativeInfinity;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None; // Smoothing would make it trail behind the hands.
            shape.enabled = false;
            transform.SetParent(holder);
            transform.localPosition = offset;
            transform.localRotation = Quaternion.identity;
        }

        public void Release(Vector3 velocity, bool thrown)
        {
            IsCarried = false;
            transform.SetParent(originalParent);
            shape.enabled = true;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = velocity;
            isThrown = thrown;
            thrownAt = thrown ? Time.time : float.NegativeInfinity;
            thrownFrom = transform.position;
        }

        /// <summary>Changes its flight, for example toward something that sucks it in or away from something that spits it out.</summary>
        public void Fling(Vector3 velocity)
        {
            body.linearVelocity = velocity;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!isThrown || collision.gameObject.CompareTag(GameTags.Player) || collision.relativeVelocity.magnitude < MinNoiseImpact)
            {
                return;
            }

            isThrown = false;
            Noise.Make(transform.position, noiseRadius, thrownFrom);
            DustPuffs.Kick(collision.GetContact(0).point, LandingDust);
        }
    }
}
