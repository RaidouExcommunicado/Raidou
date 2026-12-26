using UnityEngine;

namespace Raidou.UI
{
    /// <summary>Reads the bag's buttons once per frame. The mouse is handled by the items themselves.</summary>
    [DefaultExecutionOrder(-100)]
    public class InventoryInput : MonoBehaviour
    {
        private const float StepThreshold = 0.5f;
        private const float FirstRepeatDelay = 0.35f;
        private const float RepeatDelay = 0.13f;
        private const int ControllerButtons = 10;

        private Vector2Int heldStep;
        private Vector3 lastPointer;
        private float nextStep;

        public bool OpenPressed { get; private set; }
        public bool ClosePressed { get; private set; }
        public bool UsePressed { get; private set; }
        /// <summary>Picks up the selected item, or puts it down.</summary>
        public bool MovePressed { get; private set; }
        /// <summary>One step from item to item, or from slot to slot. X is right and Y is down, like the slots.</summary>
        public Vector2Int Step { get; private set; }
        /// <summary>True once a controller is used, until the mouse or keyboard takes over.</summary>
        public bool IsUsingController { get; private set; }

        private void Update()
        {
            OpenPressed = Input.GetButtonDown("Inventory");
            ClosePressed = Input.GetButtonDown("Cancel");
            UsePressed = Input.GetButtonDown("UseItem");
            MovePressed = Input.GetButtonDown("Submit");
            ReadStep();
            FindDevice();
        }

        private void ReadStep()
        {
            Vector2Int step = new Vector2Int(ReadAxis("MoveX", "LookX"), -ReadAxis("MoveY", "LookY"));
            bool isNew = step != heldStep;
            heldStep = step;
            Step = Vector2Int.zero;

            // The game is paused while the bag is open, so count in real time.
            if (step != Vector2Int.zero && (isNew || Time.unscaledTime >= nextStep))
            {
                nextStep = Time.unscaledTime + (isNew ? FirstRepeatDelay : RepeatDelay);
                Step = step;
            }
        }

        private void FindDevice()
        {
            bool isButtonDown = false;
            for (int i = 0; i < ControllerButtons; i++)
            {
                isButtonDown |= Input.GetKeyDown(KeyCode.JoystickButton0 + i);
            }

            if (isButtonDown)
            {
                IsUsingController = true;
            }
            else if (Input.anyKeyDown || Input.mousePosition != lastPointer)
            {
                IsUsingController = false;
            }

            lastPointer = Input.mousePosition;
        }

        private static int ReadAxis(string first, string second)
        {
            float value = Input.GetAxisRaw(first) + Input.GetAxisRaw(second);
            return Mathf.Abs(value) > StepThreshold ? (int)Mathf.Sign(value) : 0;
        }
    }
}
