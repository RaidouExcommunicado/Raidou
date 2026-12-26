using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>A lever that flips between up and down each time the player grabs it.</summary>
    public class Lever : MonoBehaviour, IPullable
    {
        [Tooltip("The fixed end of the handle, in this object's local space.")]
        [SerializeField] private Vector3 pivot = new Vector3(0f, 0f, 0.07f);
        [SerializeField] private float pulledAngle = 90f;
        [SerializeField] private float pullTime = 0.25f;

        private Vector3 startPosition;
        private Quaternion startRotation;
        private Vector3 pivotPosition;
        private Vector3 axis;
        private float travel;

        public bool IsPulled { get; private set; }

        private void Awake()
        {
            startPosition = transform.position;
            startRotation = transform.rotation;
            pivotPosition = transform.TransformPoint(pivot);
            axis = transform.right;
        }

        private void Update()
        {
            float target = IsPulled ? 1f : 0f;
            if (Mathf.Approximately(travel, target))
            {
                return;
            }

            travel = Mathf.MoveTowards(travel, target, Time.deltaTime / pullTime);
            Quaternion swing = Quaternion.AngleAxis(pulledAngle * travel, axis);
            transform.SetPositionAndRotation(pivotPosition + swing * (startPosition - pivotPosition), swing * startRotation);
        }

        public void Pull()
        {
            IsPulled = !IsPulled;
        }
    }
}
