using UnityEngine;

namespace Raidou.Player
{
    /// <summary>Tells the animator what the player is doing.</summary>
    [RequireComponent(typeof(Animator))]
    public class AnimationStateController : MonoBehaviour
    {
        private const float DampTime = 0.08f;
        private const float ArmBlendSpeed = 8f;
        private const float MinBackwardSpeed = 0.5f;
        private const int FlashlightLayer = 1;
        private const int CarryLayer = 2;

        // The values must match the "pose" conditions in Player.controller.
        private enum Pose { Move, Crouch, Slide, Air, Climb, Hang, Push, Pull }

        private static readonly int PoseId = Animator.StringToHash("pose");
        private static readonly int SpeedId = Animator.StringToHash("speed");
        private static readonly int MoveRateId = Animator.StringToHash("moveRate");
        private static readonly int StrideId = Animator.StringToHash("stride");
        private static readonly int UseId = Animator.StringToHash("use");

        private Animator animator;
        private PlayerController player;
        private PlayerClimbing climbing;
        private PlayerHands hands;
        private Flashlight flashlight;

        private void Awake()
        {
            animator = GetComponent<Animator>();
            player = GetComponentInParent<PlayerController>();
            climbing = GetComponentInParent<PlayerClimbing>();
            hands = GetComponentInParent<PlayerHands>();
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
            animator.SetFloat(MoveRateId, hands.IsDragging ? Mathf.Abs(DragRate()) : climbing.MoveRate);

            // Walk the steps backward when backing away from where the flashlight points.
            bool isBackingAway = Vector3.Dot(player.Velocity, player.transform.forward) < -MinBackwardSpeed;
            animator.SetFloat(StrideId, isBackingAway ? -1f : 1f);

            BlendArms(FlashlightLayer, flashlight.IsShining);
            BlendArms(CarryLayer, hands.IsCarrying);
        }

        private void BlendArms(int layer, bool isActive)
        {
            float weight = Mathf.MoveTowards(animator.GetLayerWeight(layer), isActive ? 1f : 0f, ArmBlendSpeed * Time.deltaTime);
            animator.SetLayerWeight(layer, weight);
        }

        private Pose CurrentPose()
        {
            if (climbing.IsActive)
            {
                return climbing.IsHanging ? Pose.Hang : Pose.Climb;
            }

            if (hands.IsDragging)
            {
                return DragRate() < 0f ? Pose.Pull : Pose.Push;
            }

            if (!player.IsGrounded)
            {
                return Pose.Air;
            }

            if (player.IsSliding)
            {
                return Pose.Slide;
            }

            return player.IsCrouching ? Pose.Crouch : Pose.Move;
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
