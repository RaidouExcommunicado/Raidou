using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>Swings a door open the first time the player grabs this switch.</summary>
    public class DoorSwitch : MonoBehaviour, IPullable
    {
        [SerializeField] private Transform door;
        [Tooltip("How far the door turns around its own Z axis, in degrees.")]
        [SerializeField] private float openAngle = -87f;
        [SerializeField] private float openTime = 1.2f;

        private Quaternion closedRotation;
        private float progress;
        private bool isOpening;

        private void Awake()
        {
            closedRotation = door.localRotation;
        }

        private void Update()
        {
            if (!isOpening || progress >= 1f)
            {
                return;
            }

            progress = Mathf.Min(1f, progress + Time.deltaTime / openTime);
            float angle = Mathf.SmoothStep(0f, openAngle, progress);
            door.localRotation = closedRotation * Quaternion.Euler(0f, 0f, angle);
        }

        public void Pull()
        {
            isOpening = true;
        }
    }
}
