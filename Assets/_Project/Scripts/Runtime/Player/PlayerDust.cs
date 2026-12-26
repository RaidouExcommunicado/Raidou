using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// Makes the player disturb the dust on the floor: footprints and puffs with every step, more when running,
    /// and clouds when jumping, landing, sliding or dragging something. Sneaking hardly raises any.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(PlayerHands))]
    public class PlayerDust : MonoBehaviour
    {
        // Heights of a toe above the ground, measured on the walking, running and sneaking animations.
        private const float LiftedHeight = 0.2f;
        private const float PlantedHeight = 0.09f;

        private const float JumpSpeed = 10f;
        private const float LongestStep = 5f; // Moving farther than this in one frame was a jump to another place.
        private const float SlideSpacing = 0.7f;
        private const float DragSpacing = 0.5f;

        [Header("Feet")]
        [SerializeField] private Transform leftToe;
        [SerializeField] private Transform rightToe;
        [Tooltip("Width and length of a footprint.")]
        [SerializeField] private Vector2 shoeSize = new Vector2(1.3f, 2.1f);
        [Tooltip("How much of the dust a step takes away.")]
        [Range(0f, 1f)]
        [SerializeField] private float printStrength = 1f;
        [Tooltip("How much of the dust around a footprint is scuffed away. Walking the same way often wears a path.")]
        [Range(0f, 1f)]
        [SerializeField] private float scuffStrength = 0.22f;
        [SerializeField] private float scuffSize = 3f;

        [Header("Dust kicked up, 1 is a crash")]
        [Tooltip("For the speed of a step, in units per second.")]
        [SerializeField] private AnimationCurve step = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(5f, 0.02f), new Keyframe(10f, 0.1f), new Keyframe(15f, 0.26f));
        [SerializeField] private float jump = 0.18f;
        [Tooltip("For the speed of the fall, in units per second.")]
        [SerializeField] private AnimationCurve landing = new AnimationCurve(new Keyframe(8f, 0f), new Keyframe(26f, 0.45f), new Keyframe(50f, 0.9f));
        [SerializeField] private float slide = 0.2f;
        [SerializeField] private float drag = 0.12f;

        private PlayerController player;
        private PlayerHands hands;
        private Vector3 lastPosition;
        private float fallSpeed;
        private float distanceSinceMark;
        private bool wasGrounded;
        private bool isLeftLifted;
        private bool isRightLifted;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            hands = GetComponent<PlayerHands>();
            lastPosition = transform.position;
            wasGrounded = true;
        }

        private void LateUpdate()
        {
            // The feet are only in place after the animator has run.
            float moved = Vector3.Distance(transform.position, lastPosition);
            lastPosition = transform.position;
            if (moved > LongestStep)
            {
                fallSpeed = 0f;
                return;
            }

            JumpAndLand();
            if (!player.IsGrounded)
            {
                isLeftLifted = isRightLifted = true;
            }
            else if (player.IsSliding)
            {
                Slide(moved);
            }
            else
            {
                isLeftLifted = Step(leftToe, isLeftLifted, true);
                isRightLifted = Step(rightToe, isRightLifted, false);
                Drag(moved);
            }

            wasGrounded = player.IsGrounded;
        }

        private void JumpAndLand()
        {
            if (!player.IsGrounded)
            {
                fallSpeed = Mathf.Max(fallSpeed, -player.Velocity.y);
                if (wasGrounded && player.Velocity.y > JumpSpeed)
                {
                    DustPuffs.Kick(transform.position, jump);
                }

                return;
            }

            float strength = landing.Evaluate(fallSpeed);
            fallSpeed = 0f;
            if (!wasGrounded && strength > 0f)
            {
                DustPuffs.Kick(transform.position, strength);
                DustTrail.Wipe(transform.position, transform.forward, Vector2.one * (2f + 5f * strength), 0.7f);
            }
        }

        /// <summary>Returns whether the foot is still off the ground.</summary>
        private bool Step(Transform toe, bool isLifted, bool isLeft)
        {
            float height = toe.position.y - transform.position.y;
            if (!isLifted || height > PlantedHeight)
            {
                return isLifted || height > LiftedHeight;
            }

            Vector3 spot = new Vector3(toe.position.x, transform.position.y, toe.position.z);
            DustTrail.Wipe(spot, transform.forward, Vector2.one * scuffSize, scuffStrength);
            DustTrail.Print(spot, transform.forward, shoeSize, printStrength, isLeft);
            DustPuffs.Kick(spot, step.Evaluate(player.Speed), player.Velocity * 0.1f);
            return false;
        }

        private void Slide(float moved)
        {
            distanceSinceMark += moved;
            if (distanceSinceMark < SlideSpacing)
            {
                return;
            }

            distanceSinceMark = 0f;
            DustTrail.Wipe(transform.position, player.Velocity, new Vector2(2.4f, 3f), 0.9f);
            DustPuffs.Kick(transform.position, slide, player.Velocity * 0.25f);
        }

        private void Drag(float moved)
        {
            if (!hands.IsDragging)
            {
                return;
            }

            distanceSinceMark += moved;
            if (distanceSinceMark < DragSpacing)
            {
                return;
            }

            distanceSinceMark = 0f;
            Bounds box = hands.Dragged.Bounds;
            Vector3 spot = new Vector3(box.center.x, box.min.y, box.center.z);
            Vector3 edge = new Vector3(Random.Range(-1f, 1f) * box.extents.x, 0f, -box.extents.z);
            DustTrail.Wipe(spot, Vector3.forward, new Vector2(box.size.x, box.size.z) * 1.1f, 0.9f);
            DustPuffs.Kick(spot + edge, drag);
        }
    }
}
