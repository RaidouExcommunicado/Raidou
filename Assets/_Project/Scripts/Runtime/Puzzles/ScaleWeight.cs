using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Puzzles
{
    /// <summary>
    /// A weight the player carries to a scale. It sits still on a pan until the player takes it off,
    /// and comes back to where it started if it gets lost.
    /// </summary>
    [RequireComponent(typeof(Carryable), typeof(Rigidbody))]
    public class ScaleWeight : MonoBehaviour
    {
        private const float SeatSpeed = 14f;
        private const float LostTime = 2.5f;
        private const float RestSpeed = 0.05f;
        private const float RestTime = 0.4f;

        [SerializeField] private float weight = 1f;
        [Tooltip("How far from its starting place it may lie before it comes back.")]
        [SerializeField] private float leash = 48f;

        private Carryable carryable;
        private Rigidbody body;
        private Collider shape;
        private Vector3 home;
        private Quaternion homeRotation;
        private float height;
        private float lostTime;
        private float restingTime;

        public float Weight => weight;
        /// <summary>The place on a pan where it sits, or null.</summary>
        public Transform Seat { get; private set; }
        /// <summary>True while it neither sits on a pan nor is in the player's hands.</summary>
        public bool IsLoose => Seat == null && !carryable.IsCarried;
        public bool IsCarried => carryable.IsCarried;
        /// <summary>True for a moment after the player threw it.</summary>
        public bool WasJustThrown => carryable.WasJustThrown;

        private void Awake()
        {
            carryable = GetComponent<Carryable>();
            body = GetComponent<Rigidbody>();
            shape = GetComponent<Collider>();
            home = transform.position;
            homeRotation = transform.rotation;
            height = shape.bounds.extents.y;
        }

        private void Update()
        {
            if (carryable.IsCarried)
            {
                Seat = null;
            }

            StayPut();

            bool isLost = IsLoose && (transform.position.y < home.y - height * 2f || Vector3.Distance(transform.position, home) > leash);
            lostTime = isLost ? lostTime + Time.deltaTime : 0f;
            if (lostTime > LostTime)
            {
                ReturnHome();
            }
        }

        private void LateUpdate()
        {
            if (Seat != null)
            {
                Vector3 place = Seat.position + Vector3.up * height;
                transform.position = Vector3.MoveTowards(transform.position, place, SeatSpeed * Time.deltaTime);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, homeRotation, SeatSpeed * 30f * Time.deltaTime);
            }
        }

        public void SitOn(Transform seat)
        {
            Seat = seat;
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.None;
        }

        /// <summary>The player can no longer take it.</summary>
        public void Lock()
        {
            shape.enabled = false;
        }

        /// <summary>Iron is too heavy to push around with the feet: once it lies still, only the hands move it.</summary>
        private void StayPut()
        {
            if (!IsLoose || body.isKinematic)
            {
                restingTime = 0f;
                return;
            }

            restingTime = body.linearVelocity.magnitude < RestSpeed ? restingTime + Time.deltaTime : 0f;
            if (restingTime > RestTime)
            {
                body.isKinematic = true;
            }
        }

        /// <summary>Puts it back where it started.</summary>
        public void ReturnHome()
        {
            Seat = null;
            lostTime = 0f;
            body.isKinematic = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = home;
            transform.SetPositionAndRotation(home, homeRotation);
        }
    }
}
