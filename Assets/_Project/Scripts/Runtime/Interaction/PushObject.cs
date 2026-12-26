using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>Lets a CharacterController knock aside light objects it walks into.</summary>
    public class PushObject : MonoBehaviour
    {
        private const float MaxDownwardPush = -0.3f;

        [SerializeField] private float pushSpeed = 6f;

        private void OnControllerColliderHit(ControllerColliderHit hit)
        {
            Rigidbody body = hit.collider.attachedRigidbody;
            bool isStandingOnIt = hit.moveDirection.y < MaxDownwardPush;
            if (body == null || body.isKinematic || isStandingOnIt)
            {
                return;
            }

            Vector3 push = new Vector3(hit.moveDirection.x, 0f, hit.moveDirection.z) * pushSpeed;
            body.linearVelocity = new Vector3(push.x, body.linearVelocity.y, push.z);
        }
    }
}
