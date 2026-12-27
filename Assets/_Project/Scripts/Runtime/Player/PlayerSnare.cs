using Raidou.Interaction;
using Raidou.Items;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// Holds the player while a <see cref="VineTrap"/> has them by the legs.
    /// Tapping the movement keys, or flicking the stick, wiggles them free. Holding a key down does nothing.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInput), typeof(Inventory))]
    public class PlayerSnare : MonoBehaviour
    {
        private const float MinPush = 0.5f;
        private const float SameDirection = 0.75f;
        private const float StickToFloor = 2f;

        [Tooltip("The body, which leans the way the player pulls.")]
        [SerializeField] private Transform model;
        [Tooltip("How quickly the vines drag the player to their middle, in units per second.")]
        [SerializeField] private float dragSpeed = 8f;
        [Tooltip("How far the body leans while pulling, in degrees.")]
        [SerializeField] private float leanAngle = 16f;
        [SerializeField] private float leanSpeed = 14f;

        private CharacterController controller;
        private PlayerController player;
        private PlayerInput input;
        private Inventory inventory;
        private VineTrap trap;
        private Vector2 lastPush;
        private Vector2 lean;
        private bool wasPushing;

        public bool IsCaught => trap != null;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            player = GetComponent<PlayerController>();
            input = GetComponent<PlayerInput>();
            inventory = GetComponent<Inventory>();
        }

        /// <summary>Called by vines the player touches. Only someone with both feet on the floor can be caught.</summary>
        public bool TryCatch(VineTrap vines)
        {
            if (IsCaught || !player.IsGrounded)
            {
                return false;
            }

            trap = vines;
            wasPushing = true; // The step into the vines is not a wiggle yet.
            lastPush = input.Move.normalized;
            inventory.Notify("Wiggle free! Tap the movement keys or flick the stick");
            return true;
        }

        /// <summary>Runs the struggle for this frame. Returns true while the player cannot walk.</summary>
        public bool Tick()
        {
            if (IsCaught)
            {
                DragToMiddle();
                if (HasWiggled() && trap.Loosen(input.Move))
                {
                    trap = null;
                }
            }

            Lean();
            return IsCaught;
        }

        /// <summary>Somebody else pulls the player out. Counts as much as one wiggle.</summary>
        public void PullFree(Vector3 direction)
        {
            if (IsCaught && trap.Loosen(new Vector2(direction.x, direction.z).normalized))
            {
                trap = null;
            }
        }

        private void DragToMiddle()
        {
            Vector3 toMiddle = trap.transform.position - transform.position;
            toMiddle.y = 0f;
            Vector3 step = Vector3.ClampMagnitude(toMiddle, dragSpeed * Time.deltaTime);
            controller.Move(step + Vector3.down * StickToFloor * Time.deltaTime);
        }

        /// <summary>True when a movement key goes down or the stick is flicked another way.</summary>
        private bool HasWiggled()
        {
            Vector2 push = input.Move.normalized;
            bool isPushing = input.Move.magnitude > MinPush;
            bool isNew = isPushing && (!wasPushing || Vector2.Dot(push, lastPush) < SameDirection);
            wasPushing = isPushing;
            if (isNew)
            {
                lastPush = push;
            }

            return isNew;
        }

        private void Lean()
        {
            Vector2 wanted = IsCaught ? input.Move * leanAngle : Vector2.zero;
            lean = Vector2.Lerp(lean, wanted, 1f - Mathf.Exp(-leanSpeed * Time.deltaTime));
            Quaternion tilt = Quaternion.Euler(lean.y, 0f, -lean.x);
            model.localRotation = Quaternion.Inverse(transform.rotation) * tilt * transform.rotation;
        }
    }
}
