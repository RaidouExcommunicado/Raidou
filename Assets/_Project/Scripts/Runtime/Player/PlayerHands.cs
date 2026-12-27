using System;
using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// Holding grab uses whatever is in front of the player: pulls a lever, picks up a small object or takes hold of a heavy one.
    /// With nothing else in reach it takes the companion's hand. Letting go releases it, and jump throws a carried object.
    /// </summary>
    public class PlayerHands : MonoBehaviour
    {
        private const float LowestReach = 1f;
        private const float MaxDragAngle = 60f;
        private const float WaistHeight = 1.5f;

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
        private PlayerInput input;
        private PlayerSnare snare;
        private PlayerTeamwork teamwork;
        private Carryable carried;
        private Draggable dragged;

        /// <summary>Raised when the player pulls a lever or throws something.</summary>
        public event Action Used;

        public bool IsCarrying => carried != null;
        public bool IsDragging => dragged != null;
        public bool IsHolding => IsCarrying || IsDragging;
        public Draggable Dragged => dragged;
        public float DragSpeed => dragSpeed * Help;
        /// <summary>How much faster heavy things move because somebody helps. 1 is alone.</summary>
        public float Help { get; set; } = 1f;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            player = GetComponent<PlayerController>();
            input = GetComponent<PlayerInput>();
            snare = GetComponent<PlayerSnare>();
            teamwork = GetComponent<PlayerTeamwork>();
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
                if (!input.GrabHeld || !player.IsGrounded || snare.IsCaught)
                {
                    dragged = null;
                }
            }
            else if (input.GrabPressed && !player.IsHanging && !teamwork.IsBusy)
            {
                Reach();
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

        /// <summary>Lets go of a heavy object that the player was holding on to.</summary>
        public void LoseGrip()
        {
            dragged = null;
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

        /// <summary>Uses the nearest thing in front of the player.</summary>
        private void Reach()
        {
            Vector3 ahead = transform.position + transform.forward * reachForward;
            int count = Physics.OverlapCapsuleNonAlloc(
                ahead + Vector3.up * LowestReach, ahead + Vector3.up * reachUp, reachRadius, nearby, ~0, QueryTriggerInteraction.Collide);

            if (TryFindNearest(count, out IPullable pullable))
            {
                pullable.Pull();
                Used?.Invoke();
            }
            else if (TryFindNearest(count, out Carryable carryable))
            {
                carried = carryable;
                carried.PickUp(transform, holdOffset);
            }
            else if (player.IsGrounded && TryFindNearest(count, out Draggable draggable))
            {
                TakeHold(draggable);
            }
            else
            {
                teamwork.OfferHand();
            }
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
