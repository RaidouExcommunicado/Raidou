using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>A heavy object the player can push and pull while holding on to it.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class Draggable : MonoBehaviour
    {
        private const float Clearance = 0.1f;

        private readonly Collider[] blockers = new Collider[16];

        private BoxCollider box;

        public Bounds Bounds => box.bounds;

        private void Awake()
        {
            box = GetComponent<BoxCollider>();

            // Too heavy to be nudged by walking into it.
            GetComponent<Rigidbody>().isKinematic = true;
        }

        /// <summary>Moves the object unless something other than the person holding it is in the way.</summary>
        public bool TryMove(Vector3 step, Collider holder)
        {
            Vector3 center = transform.TransformPoint(box.center) + step;
            Vector3 halfSize = Vector3.Scale(box.size, transform.lossyScale) * 0.5f;
            halfSize = new Vector3(Mathf.Abs(halfSize.x), Mathf.Abs(halfSize.y), Mathf.Abs(halfSize.z)) - Vector3.one * Clearance;

            int count = Physics.OverlapBoxNonAlloc(center, halfSize, blockers, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (blockers[i] != box && blockers[i] != holder)
                {
                    return false;
                }
            }

            transform.position += step;
            Physics.SyncTransforms();
            return true;
        }
    }
}
