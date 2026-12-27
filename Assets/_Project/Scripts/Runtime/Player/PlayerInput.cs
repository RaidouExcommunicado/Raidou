using UnityEngine;

namespace Raidou.Player
{
    /// <summary>Reads the player's controls once per frame. Bindings are in Project Settings > Input Manager.</summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInput : MonoBehaviour
    {
        private const float TriggerThreshold = 0.5f;
        private const float MinLookInput = 0.3f;

        public Vector2 Move { get; private set; }
        /// <summary>Where the arrow keys or the right stick aim, separately from where the player walks.</summary>
        public Vector2 Look { get; private set; }
        public bool IsLooking => Look.magnitude > MinLookInput;
        /// <summary>True once the mouse has moved, until the arrow keys or the right stick take over aiming.</summary>
        public bool IsPointing { get; private set; }
        /// <summary>Where the mouse is on the screen, in pixels.</summary>
        public Vector2 PointerPosition { get; private set; }
        public bool RunHeld { get; private set; }
        public bool SneakHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool GrabHeld { get; private set; }
        public bool GrabPressed { get; private set; }
        public bool FlashlightPressed { get; private set; }
        /// <summary>Calls the companion.</summary>
        public bool CallPressed { get; private set; }
        /// <summary>While true the controls do nothing, for example because the bag is open.</summary>
        public bool IsPaused { get; set; }

        private bool mustReleaseGrab;

        private void Start()
        {
            PointerPosition = Input.mousePosition;
        }

        private void Update()
        {
            if (IsPaused)
            {
                LetGo();
                return;
            }

            bool wasGrabbing = GrabHeld;
            bool isGrabbing = Input.GetButton("Grab") || Input.GetAxisRaw("GrabTrigger") > TriggerThreshold;
            mustReleaseGrab &= isGrabbing;

            Move = ReadStick("MoveX", "MoveY");
            Look = ReadStick("LookX", "LookY");
            RunHeld = Input.GetButton("Run");
            SneakHeld = Input.GetButton("Sneak") || Input.GetAxisRaw("SneakTrigger") > TriggerThreshold;
            JumpPressed = Input.GetButtonDown("Jump");
            GrabHeld = isGrabbing && !mustReleaseGrab;
            GrabPressed = GrabHeld && !wasGrabbing;
            FlashlightPressed = Input.GetButtonDown("Flashlight");
            CallPressed = Input.GetButtonDown("Call");
            ReadPointer();
        }

        private void LetGo()
        {
            Move = Look = Vector2.zero;
            RunHeld = SneakHeld = JumpPressed = GrabHeld = GrabPressed = FlashlightPressed = CallPressed = false;
            mustReleaseGrab = true; // A click that closes the bag must not also grab something.
        }

        private void ReadPointer()
        {
            Vector2 position = Input.mousePosition;
            bool hasMoved = position != PointerPosition;
            PointerPosition = position;
            IsPointing = !IsLooking && (IsPointing || hasMoved);
        }

        private static Vector2 ReadStick(string horizontal, string vertical)
        {
            return Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw(horizontal), Input.GetAxisRaw(vertical)), 1f);
        }
    }
}
