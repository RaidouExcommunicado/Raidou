using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Puzzles
{
    /// <summary>A drum with a picture on each side. Pulling its handle turns it to the next one.</summary>
    public class PictureDrum : MonoBehaviour
    {
        [SerializeField] private PullHandle handle;
        [Tooltip("The part that turns around its own up axis.")]
        [SerializeField] private Transform drum;
        [SerializeField] private int pictures = 6;
        [SerializeField] private int startPicture;
        [Tooltip("Degrees per second.")]
        [SerializeField] private float turnSpeed = 220f;

        private Quaternion restRotation;
        private float angle;
        private float targetAngle;

        /// <summary>The picture that faces the player, counted from 0.</summary>
        public int Picture { get; private set; }
        public bool CanTurn { get; set; } = true;
        public bool IsStill => Mathf.Approximately(angle, targetAngle);

        private void Awake()
        {
            restRotation = drum.localRotation;
            Picture = startPicture;
            angle = targetAngle = Picture * StepAngle;
            Place();
            handle.Pulled += Turn;
        }

        private float StepAngle => 360f / pictures;

        private void Update()
        {
            if (!IsStill)
            {
                angle = Mathf.MoveTowards(angle, targetAngle, turnSpeed * Time.deltaTime);
                Place();
            }
        }

        /// <summary>Turns on, never back, until it shows the picture it started with.</summary>
        public void ReturnToStart()
        {
            while (Picture != startPicture)
            {
                Step();
            }
        }

        private void Turn()
        {
            if (CanTurn)
            {
                Step();
            }
        }

        private void Step()
        {
            Picture = (Picture + 1) % pictures;
            targetAngle += StepAngle;
        }

        private void Place()
        {
            drum.localRotation = restRotation * Quaternion.Euler(0f, angle, 0f);
        }
    }
}
