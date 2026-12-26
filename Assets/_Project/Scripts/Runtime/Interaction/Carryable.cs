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

        [Tooltip("How far away enemies hear a thrown object land.")]
        [SerializeField] private float noiseRadius = 80f;

        private Rigidbody body;
        private Collider shape;
        private Transform originalParent;
        private bool isThrown;
        private Vector3 thrownFrom;

        public float Radius { get; private set; }

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            shape = GetComponent<Collider>();
            originalParent = transform.parent;
            Radius = shape.bounds.extents.x;
        }

        public void PickUp(Transform holder, Vector3 offset)
        {
            isThrown = false;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None; // Smoothing would make it trail behind the hands.
            shape.enabled = false;
            transform.SetParent(holder);
            transform.localPosition = offset;
            transform.localRotation = Quaternion.identity;
        }

        public void Release(Vector3 velocity, bool thrown)
        {
            transform.SetParent(originalParent);
            shape.enabled = true;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = velocity;
            isThrown = thrown;
            thrownFrom = transform.position;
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
