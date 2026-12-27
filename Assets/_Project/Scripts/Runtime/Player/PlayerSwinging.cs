using Raidou.Core;
using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// Holding grab near a <see cref="SwingRope"/> catches it. Pushing left and right in time with the swing builds it up,
    /// up and down climb it, and jump leaps off with all the speed of the swing.
    /// </summary>
    public class PlayerSwinging : MonoBehaviour
    {
        private const float InputThreshold = 0.5f;
        private const float MaxStep = 1f / 30f;
        private const float BumpDistance = 0.3f;
        private const float BumpBounce = 0.3f;
        private const float SettleSpeed = 9f;
        private const float LeanFade = 9f;
        private const float LegSpeed = 9f;
        private const float CreakSpeed = 0.35f;

        [Header("Reach")]
        [Tooltip("How far from the hands something can be caught.")]
        [SerializeField] private float reach = 2.2f;
        [Tooltip("How high above the feet the hands hold on, as in the swing animation.")]
        [SerializeField] private float handHeight = 3.1f;

        [Header("Swinging")]
        [SerializeField] private float gravity = 52f;
        [Tooltip("How hard the player pushes the swing, in units per second squared.")]
        [SerializeField] private float pushStrength = 12f;
        [Tooltip("How quickly a swing dies down by itself.")]
        [SerializeField] private float drag = 0.16f;
        [Tooltip("The steepest swing, in degrees from straight down.")]
        [SerializeField] private float maxAngle = 56f;
        [SerializeField] private float climbSpeed = 7f;
        [Tooltip("How much hanging on tires the hands. 1 is as hard as a normal pull.")]
        [SerializeField] private float strain = 0.17f;

        [Header("Letting go")]
        [Tooltip("Extra speed of a leap: along the swing and up.")]
        [SerializeField] private Vector2 leap = new Vector2(3f, 14f);
        [Tooltip("How long before anything can be caught again.")]
        [SerializeField] private float regrabDelay = 0.3f;

        [Header("Look")]
        [Tooltip("The body, which leans with the rope.")]
        [SerializeField] private Transform model;
        [SerializeField] private float turnSpeed = 9f;

        [Header("Sound")]
        [SerializeField] private AudioClip grabSound;
        [SerializeField] private AudioClip creakSound;
        [SerializeField] private AudioClip leapSound;

        private CharacterController controller;
        private PlayerController player;
        private PlayerInput input;
        private PlayerHands hands;
        private PlayerClimbing climbing;
        private PlayerGrip grip;

        private SwingRope rope;
        private SwingRope lastRope;
        private Vector3 settling;
        private float handsAt;
        private float angle;
        private float speed;
        private float facing;
        private float lean;
        private float nextGrabTime;
        private bool mustReleaseGrab;

        public bool IsActive => rope != null;
        public SwingRope Rope => rope;
        /// <summary>How far the rope is from hanging straight down, in degrees along its axis.</summary>
        public float Angle => angle * Mathf.Rad2Deg;
        public bool IsClimbing { get; private set; }
        /// <summary>Where the legs go: -1 trail behind, 1 kick forward.</summary>
        public float Legs { get; private set; }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            player = GetComponent<PlayerController>();
            input = GetComponent<PlayerInput>();
            hands = GetComponent<PlayerHands>();
            climbing = GetComponent<PlayerClimbing>();
            grip = GetComponent<PlayerGrip>();
        }

        /// <summary>Runs swinging for this frame. Returns true while a rope carries the player.</summary>
        public bool Tick()
        {
            if (!input.GrabHeld)
            {
                mustReleaseGrab = false;
            }

            if (rope == null && (!input.GrabHeld || player.IsGrounded || climbing.IsActive))
            {
                lastRope = null;
            }

            if (rope == null)
            {
                TryGrab();
            }
            else if (!input.GrabHeld || !rope.isActiveAndEnabled)
            {
                LetGo(SwingVelocity());
            }
            else if (input.JumpPressed)
            {
                Leap();
            }
            else
            {
                Swing(Mathf.Min(Time.deltaTime, MaxStep));
            }

            Lean();
            return IsActive;
        }

        /// <summary>Something pulled the player off. The grab key has to be let go before it works again.</summary>
        public void LoseGrip()
        {
            if (IsActive)
            {
                LetGo(SwingVelocity());
                mustReleaseGrab = true;
            }
        }

        private void TryGrab()
        {
            if (!input.GrabHeld || mustReleaseGrab || Time.time < nextGrabTime || hands.IsHolding || climbing.IsActive)
            {
                return;
            }

            Vector3 reachingHands = transform.position + Vector3.up * handHeight;
            foreach (SwingRope candidate in SwingRope.All)
            {
                // The rope that was just let go still swings along beside the player.
                if (candidate != lastRope && candidate.TryReach(reachingHands, reach, out float place))
                {
                    Catch(candidate, place, reachingHands);
                    return;
                }
            }
        }

        private void Catch(SwingRope caught, float place, Vector3 reachingHands)
        {
            rope = caught;
            handsAt = place;
            Vector3 fromTop = reachingHands - rope.Top;
            angle = Mathf.Atan2(Vector3.Dot(fromTop, rope.Axis), -fromTop.y);
            speed = Vector3.Dot(player.Velocity, Tangent) / handsAt;
            facing = Vector3.Dot(transform.forward, rope.Axis) < 0f ? -1f : 1f;
            settling = transform.position - FeetPosition();
            Sound.Play(grabSound, reachingHands);
        }

        private void Swing(float step)
        {
            Climb(step);

            float push = Mathf.Abs(input.Move.x) > InputThreshold ? input.Move.x * Mathf.Sign(rope.Axis.x) : 0f;
            if (push != 0f)
            {
                facing = Mathf.Sign(push);
            }

            float lastSpeed = speed;
            float pull = -gravity * Mathf.Sin(angle) + (push * pushStrength + rope.Wind) * Mathf.Cos(angle);
            speed += (pull / handsAt - drag * speed) * step;
            angle += speed * step;
            KeepInBounds();
            CreakAtTurn(lastSpeed);

            Follow(step);
            Quaternion wanted = Quaternion.LookRotation(rope.Axis * facing);
            transform.rotation = Quaternion.Slerp(transform.rotation, wanted, turnSpeed * step);
            Legs = Mathf.MoveTowards(Legs, Mathf.Clamp(speed * facing * 1.4f, -1f, 1f), LegSpeed * step);

            rope.Hold(rope.Top + Down * handsAt, handsAt);
            if (grip != null)
            {
                grip.Strain(strain); // May make the player let go.
            }
        }

        private void Climb(float step)
        {
            float way = Mathf.Abs(input.Move.y) > InputThreshold ? input.Move.y : 0f;
            float next = Mathf.Clamp(handsAt + rope.SlipStep - way * climbSpeed * step, rope.HighestGrip, rope.LowestGrip);
            IsClimbing = way != 0f && !Mathf.Approximately(next, handsAt);
            speed *= handsAt / next; // A shorter rope swings faster.
            handsAt = next;
        }

        private void KeepInBounds()
        {
            float limit = maxAngle * Mathf.Deg2Rad;
            if (Mathf.Abs(angle) > limit)
            {
                angle = Mathf.Clamp(angle, -limit, limit);
                speed = 0f;
            }
        }

        /// <summary>Moves the body to the rope. Bumping into something bounces the swing back.</summary>
        private void Follow(float step)
        {
            settling = Vector3.Lerp(settling, Vector3.zero, SettleSpeed * step);
            Vector3 target = FeetPosition() + settling;
            controller.Move(target - transform.position);

            Vector3 missed = target - transform.position;
            if (missed.magnitude > BumpDistance)
            {
                Vector3 fromTop = transform.position - settling - FeetPosition() + Down * handsAt;
                angle = Mathf.Atan2(Vector3.Dot(fromTop, rope.Axis), -fromTop.y);
                speed *= -BumpBounce;
                settling = transform.position - FeetPosition();
            }
        }

        private void CreakAtTurn(float lastSpeed)
        {
            if (lastSpeed * speed >= 0f || Mathf.Abs(angle) < CreakSpeed)
            {
                return;
            }

            Sound.Play(creakSound, rope.Top, Mathf.Clamp01(Mathf.Abs(angle)), Random.Range(0.9f, 1.1f));
            if (rope.NoiseRadius > 0f)
            {
                Noise.Make(transform.position, rope.NoiseRadius);
            }
        }

        private void Leap()
        {
            Vector3 velocity = SwingVelocity();
            float way = Mathf.Abs(input.Move.x) > InputThreshold ? Mathf.Sign(input.Move.x) : 0f;
            velocity += Vector3.right * (way * leap.x);
            velocity.y = Mathf.Max(velocity.y, 0f) + leap.y;
            Sound.Play(leapSound, transform.position, 0.7f);
            LetGo(velocity);
        }

        private void LetGo(Vector3 velocity)
        {
            rope.LetGo();
            lastRope = rope;
            rope = null;
            IsClimbing = false;
            nextGrabTime = Time.time + regrabDelay;
            player.Launch(velocity);
        }

        /// <summary>The direction from the top of the rope to the hands.</summary>
        private Vector3 Down => rope.Axis * Mathf.Sin(angle) + Vector3.down * Mathf.Cos(angle);
        private Vector3 Tangent => rope.Axis * Mathf.Cos(angle) + Vector3.up * Mathf.Sin(angle);

        private Vector3 SwingVelocity()
        {
            return Tangent * (speed * handsAt);
        }

        private Vector3 FeetPosition()
        {
            return rope.Top + Down * (handsAt + handHeight) - transform.forward * rope.Thickness;
        }

        /// <summary>Tilts the body along the rope, and back upright after letting go.</summary>
        private void Lean()
        {
            float fade = 1f - Mathf.Exp(-LeanFade * Time.deltaTime);
            float side = IsActive ? Mathf.Sign(rope.Axis.x) : 1f;
            lean = Mathf.Lerp(lean, IsActive ? Angle * side : 0f, IsActive ? 1f : fade);
            if (Mathf.Abs(lean) > 0.1f)
            {
                Quaternion tilt = Quaternion.Euler(0f, 0f, lean);
                model.localRotation = Quaternion.Inverse(transform.rotation) * tilt * transform.rotation;
            }
        }
    }
}
