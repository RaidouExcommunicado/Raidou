using UnityEngine;

namespace Raidou.Player
{
    /// <summary>Tells the animator what the player is doing.</summary>
    [RequireComponent(typeof(Animator))]
    public class AnimationStateController : MonoBehaviour
    {
        private const float DampTime = 0.08f;
        private const float ArmBlendSpeed = 8f;
        private const int FlashlightLayer = 1;
        private const int CarryLayer = 2;

        private static readonly int PoseId = Animator.StringToHash("pose");
        private static readonly int SpeedId = Animator.StringToHash("speed");
        private static readonly int MoveRateId = Animator.StringToHash("moveRate");
        private static readonly int LegsId = Animator.StringToHash("legs");
        private static readonly int UseId = Animator.StringToHash("use");

        private Animator animator;
        private PlayerController player;
        private PlayerClimbing climbing;
        private PlayerSwinging swinging;
        private PlayerHands hands;
        private PlayerTeamwork teamwork;
        private Flashlight flashlight;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            player = GetComponentInParent<PlayerController>();
            climbing = GetComponentInParent<PlayerClimbing>();
            swinging = GetComponentInParent<PlayerSwinging>();
            hands = GetComponentInParent<PlayerHands>();
            teamwork = GetComponentInParent<PlayerTeamwork>();
            flashlight = GetComponentInParent<Flashlight>();
        }

        private void OnEnable()
        {
            hands.Used += PlayUse;
        }

        private void OnDisable()
        {
            hands.Used -= PlayUse;
        }

        private void LateUpdate()
        {
            animator.SetInteger(PoseId, (int)CurrentPose());
            animator.SetFloat(SpeedId, player.Speed, DampTime, Time.deltaTime);
            animator.SetFloat(MoveRateId, MoveRate());
            animator.SetFloat(LegsId, swinging.Legs);

            BlendArms(FlashlightLayer, flashlight.IsInHand);
            BlendArms(CarryLayer, hands.IsCarrying);
        }

        private void BlendArms(int layer, bool isActive)
        {
            float weight = Mathf.MoveTowards(animator.GetLayerWeight(layer), isActive ? 1f : 0f, ArmBlendSpeed * Time.deltaTime);
            animator.SetLayerWeight(layer, weight);
        }

        private float MoveRate()
        {
            if (hands.IsDragging)
            {
                return Mathf.Abs(DragRate());
            }

            return swinging.IsClimbing || teamwork.IsBusy ? 1f : climbing.MoveRate;
        }

        private BodyPose CurrentPose()
        {
            if (player.IsDown)
            {
                return BodyPose.Down;
            }

            if (teamwork.IsBusy)
            {
                return teamwork.Pose;
            }

            if (swinging.IsActive)
            {
                return swinging.IsClimbing ? BodyPose.Climb : BodyPose.Swing;
            }

            if (climbing.IsActive)
            {
                return climbing.IsHanging ? BodyPose.Hang : BodyPose.Climb;
            }

            if (hands.IsDragging)
            {
                return DragRate() < 0f ? BodyPose.Pull : BodyPose.Push;
            }

            if (!player.IsGrounded)
            {
                return BodyPose.Air;
            }

            if (player.IsSliding)
            {
                return BodyPose.Slide;
            }

            return player.IsCrouching ? BodyPose.Crouch : BodyPose.Move;
        }

        /// <summary>Speed along the direction the player faces: negative while pulling.</summary>
        private float DragRate()
        {
            return Vector3.Dot(player.Velocity, player.transform.forward) / hands.DragSpeed;
        }

        private void PlayUse()
        {
            animator.SetTrigger(UseId);
        }
    }
}
