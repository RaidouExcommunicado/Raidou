using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>Carries the player along. Put it on anything that can be stood on and is moved by something else.</summary>
    [DefaultExecutionOrder(-50)] // After whatever moves it, before the player.
    public class Platform : MonoBehaviour
    {
        private Vector3 lastPosition;

        /// <summary>How far it moved this frame.</summary>
        public Vector3 Step { get; private set; }

        private void Awake()
        {
            lastPosition = transform.position;
        }

        private void Update()
        {
            Step = transform.position - lastPosition;
            lastPosition = transform.position;
            if (Step != Vector3.zero)
            {
                Physics.SyncTransforms(); // So the player finds the floor where it is now.
            }
        }
    }
}
