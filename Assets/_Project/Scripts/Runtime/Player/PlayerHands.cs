using System;
using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// Holding grab uses whatever is in front of the player: pulls a lever, picks up a small object or takes hold of a heavy one.
    /// Letting go releases it, and jump throws a carried object.
    /// </summary>
    public class PlayerHands : MonoBehaviour
    {
        private const float LowestReach = 1f;
        private const float MaxDragAngle = 60f;
        private const float WaistHeight = 1.5f;
        private const int ReachDirections = 8;

        [Header("Reach")]
        [SerializeField] private float reachForward = 1.2f;
        [SerializeField] private float reachUp = 5.3f;
        [SerializeField] private float reachRadius = 1.8f;

        [Header("Heavy objects")]
        [SerializeField] private float dragSpeed = 4f;

        [Header("Small objects")]
        [Tooltip("Where a carried object sits, relative to the feet.")]
        [SerializeField] private Vector3 holdOffset = new Vector3(0f, 2.3f, 2.1f);
        [Tooltip("Forward and upward speed of a throw.")]
        [SerializeField] private Vector2 throwSpeed = new Vector2(28f, 12f);

        private readonly Collider[] nearby = new Collider[32];

        private CharacterController controller;
        private PlayerController player;
        private PlayerClimbing climbing;
        private PlayerInput input;
        private Flashlight flashlight;
        private Carryable carried;
        private Draggable dragged;

        /// <summary>Raised when the player pulls a lever or throws something.</summary>
        public event Action Used;

        public bool IsCarrying => carried != null;
        public bool IsDragging => dragged != null;
        public bool IsHolding => IsCarrying || IsDragging;
        public Draggable Dragged => dragged;
        public float DragSpeed => dragSpeed;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            player = GetComponent<PlayerController>();
            climbing = GetComponent<PlayerClimbing>();
            input = GetComponent<PlayerInput>();
            flashlight = GetComponent<Flashlight>();
        }

        /// <summary>Runs the hands for this frame. Returns true if they used up the jump press.</summary>
        public bool Tick()
        {
            if (IsCarrying)
            {
                return UpdateCarrying();
            }

            if (IsDragging)
            {
                if (!input.GrabHeld || !player.IsGrounded)
                {
                    dragged = null;
                }
            }
            else if (input.GrabPressed && !climbing.IsActive)
            {
                bool isTurnedAway = flashlight.IsFollowingMouse;
                if (!Reach(transform.forward) && isTurnedAway && player.IsGrounded)
                {
                    ReachAround();
                }
            }

            return false;
        }

        /// <summary>Heavy objects only move straight toward or away from the player.</summary>
        public Vector3 LimitToDragAxis(Vector3 move)
        {
            return Vector3.Project(move, transform.forward);
        }

        /// <summary>Moves the held heavy object and returns how far the player may move with it.</summary>
        public Vector3 Drag(Vector3 step)
        {
            bool isPulling = Vector3.Dot(step, transform.forward) < 0f;
            if (isPulling && IsBlockedBehind(step))
            {
                return Vector3.zero;
            }

            return dragged.TryMove(step, controller) ? step : Vector3.zero;
        }

        private bool UpdateCarrying()
        {
            if (input.JumpPressed)
            {
                LetGoOfCarried(transform.forward * throwSpeed.x + Vector3.up * throwSpeed.y, true);
                Used?.Invoke();
                return true;
            }

            if (!input.GrabHeld)
            {
                LetGoOfCarried(player.Velocity, false);
            }

            return false;
        }

        private void LetGoOfCarried(Vector3 velocity, bool isThrown)
        {
            // Keep the object on the player's side of a wall they are standing against.
            Vector3 chest = transform.position + Vector3.up * holdOffset.y;
            Vector3 toObject = carried.transform.position - chest;
            if (Physics.Raycast(chest, toObject.normalized, out RaycastHit wall, toObject.magnitude + carried.Radius, ~0, QueryTriggerInteraction.Ignore))
            {
                carried.transform.position = wall.point - toObject.normalized * carried.Radius;
            }

            carried.Release(velocity, isThrown);
            carried = null;
        }

        /// <summary>The mouse can turn the player away from the thing they stand next to, so feel around on every side.</summary>
        private void ReachAround()
        {
            Vector3 facing = transform.forward;
            for (int turn = 1; turn < ReachDirections; turn++)
            {
                // Try the nearest directions first: a step left, a step right, two steps left and so on.
                float side = turn % 2 == 0 ? 1f : -1f;
                float angle = side * ((turn + 1) / 2) * 360f / ReachDirections;
                Vector3 direction = Quaternion.Euler(0f, angle, 0f) * facing;
                player.Face(direction);
                if (Reach(direction))
                {
                    return;
                }
            }

            player.Face(facing);
        }

        /// <summary>Uses the nearest thing in this direction. Returns false if there is nothing.</summary>
        private bool Reach(Vector3 direction)
        {
            Vector3 ahead = transform.position + direction * reachForward;
            int count = Physics.OverlapCapsuleNonAlloc(
                ahead + Vector3.up * LowestReach, ahead + Vector3.up * reachUp, reachRadius, nearby, ~0, QueryTriggerInteraction.Collide);

            if (TryFindNearest(count, out IPullable pullable))
            {
                pullable.Pull();
                Used?.Invoke();
                return true;
            }

            if (TryFindNearest(count, out Carryable carryable))
            {
                carried = carryable;
                carried.PickUp(transform, holdOffset);
                return true;
            }

            if (player.IsGrounded && TryFindNearest(count, out Draggable draggable))
            {
                TakeHold(draggable);
            }

            return IsDragging;
        }

        private void TakeHold(Draggable draggable)
        {
            Vector3 waist = transform.position + Vector3.up * WaistHeight;
            if (!Physics.Raycast(waist, transform.forward, out RaycastHit hit, controller.radius + reachForward + reachRadius, ~0, QueryTriggerInteraction.Ignore) ||
                hit.collider.GetComponentInParent<Draggable>() != draggable)
            {
                return;
            }

            Vector3 intoObject = -hit.normal;
            intoObject.y = 0f;
            if (Vector3.Angle(transform.forward, intoObject) <= MaxDragAngle)
            {
                player.Face(intoObject);
                dragged = draggable;
            }
        }

        private bool IsBlockedBehind(Vector3 step)
        {
            float radius = controller.radius * 0.9f;
            Vector3 bottom = transform.position + Vector3.up * (radius + controller.stepOffset);
            Vector3 top = transform.position + Vector3.up * (controller.height - radius);
            float distance = step.magnitude + controller.skinWidth;
            return Physics.CapsuleCast(bottom, top, radius, step.normalized, distance, ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore);
        }

        private bool TryFindNearest<T>(int count, out T nearest) where T : class
        {
            nearest = null;
            float nearestDistance = float.MaxValue;
            Vector3 chest = transform.position + Vector3.up * holdOffset.y;

            for (int i = 0; i < count; i++)
            {
                float distance = (nearby[i].bounds.center - chest).sqrMagnitude;
                if (distance < nearestDistance && nearby[i].TryGetComponent(out T found))
                {
                    nearest = found;
                    nearestDistance = distance;
                }
            }

            return nearest != null;
        }
    }
}
