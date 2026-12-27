using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// Turns the head, and the arm that holds the flashlight, toward what the player aims at.
    /// The rest of the body keeps its animation and faces where the player walks.
    /// </summary>
    [DefaultExecutionOrder(-10)]
    [RequireComponent(typeof(PlayerAim), typeof(Flashlight))]
    public class AimPose : MonoBehaviour
    {
        private const float ArmBlendSpeed = 8f;
        private const float ArmStretch = 0.94f;
        private const float NeckShare = 0.35f;
        private const float SameSideAngle = 170f;

        [Header("Head")]
        [SerializeField] private Transform neck;
        [SerializeField] private Transform head;
        [Tooltip("How far the head can turn to either side of the body, in degrees.")]
        [SerializeField] private float maxHeadTurn = 120f;
        [Tooltip("How far the head can look down and up, in degrees.")]
        [SerializeField] private Vector2 headTilt = new Vector2(-30f, 40f);
        [SerializeField] private float headSpeed = 10f;

        [Header("Arm with the flashlight")]
        [SerializeField] private Transform upperArm;
        [SerializeField] private Transform foreArm;
        [SerializeField] private Transform hand;
        [Tooltip("How far the arm reaches across the chest and behind the back, in degrees. The wrist does the rest.")]
        [SerializeField] private Vector2 armTurn = new Vector2(-30f, 140f);
        [SerializeField] private float armSpeed = 14f;

        private PlayerAim aim;
        private Flashlight flashlight;
        private Vector2 headAngles;
        private Vector2 armAngles;
        private float armWeight;
        private float bodyTurn;

        private void Awake()
        {
            aim = GetComponent<PlayerAim>();
            flashlight = GetComponent<Flashlight>();
            bodyTurn = transform.eulerAngles.y;
        }

        // After the animator, and before the hair, the scarf and the flashlight itself.
        // The animator keeps writing its own pose while the game is paused, so this has to run then too.
        private void LateUpdate()
        {
            StayOnTarget();
            TurnHead();
            PointArm();
        }

        /// <summary>When the body turns, the head and the arm must not swing along with it.</summary>
        private void StayOnTarget()
        {
            float turned = Mathf.DeltaAngle(bodyTurn, transform.eulerAngles.y);
            bodyTurn += turned;
            if (aim.IsAiming)
            {
                headAngles.x = Mathf.Clamp(Mathf.DeltaAngle(turned, headAngles.x), -maxHeadTurn, maxHeadTurn);
                armAngles.x = ClampArm(armAngles.x - turned);
            }
        }

        private void TurnHead()
        {
            Vector2 animated = AnglesTo(head.forward);
            Vector2 wanted = animated;
            if (aim.IsAiming)
            {
                wanted = AnglesTo(aim.LookTarget - head.position);
                wanted.x = Mathf.Clamp(StayOnSameSide(wanted.x), -maxHeadTurn, maxHeadTurn);
                wanted.y = Mathf.Clamp(wanted.y, headTilt.x, headTilt.y);
            }

            headAngles = Vector2.Lerp(headAngles, wanted, Ease(headSpeed));
            Vector2 change = headAngles - animated;
            Quaternion side = Quaternion.AngleAxis(headAngles.x, Vector3.up);
            neck.rotation = Quaternion.AngleAxis(change.x * NeckShare, Vector3.up) * neck.rotation;
            head.rotation = Quaternion.AngleAxis(change.x * (1f - NeckShare), Vector3.up) * head.rotation;
            head.rotation = Quaternion.AngleAxis(-change.y, side * transform.right) * head.rotation;
        }

        /// <summary>Straight behind the back both sides are equally far, so the head keeps looking over the same shoulder.</summary>
        private float StayOnSameSide(float turn)
        {
            bool isOtherSide = turn * headAngles.x < 0f;
            return isOtherSide && Mathf.Abs(turn) > SameSideAngle ? -turn : turn;
        }

        private void PointArm()
        {
            armWeight = Mathf.MoveTowards(armWeight, flashlight.IsInHand ? 1f : 0f, ArmBlendSpeed * Time.deltaTime);
            if (armWeight <= 0f)
            {
                return;
            }

            Vector2 wanted = AnglesTo(flashlight.Direction);
            wanted.x = ClampArm(wanted.x);
            armAngles = Vector2.Lerp(armAngles, wanted, Ease(armSpeed));

            Quaternion body = transform.rotation;
            Quaternion grip = Quaternion.LookRotation(flashlight.Direction) * Quaternion.Inverse(body) * hand.rotation;
            float length = Vector3.Distance(upperArm.position, foreArm.position) + Vector3.Distance(foreArm.position, hand.position);
            Vector3 reach = body * Quaternion.Euler(-armAngles.y, armAngles.x, 0f) * Vector3.forward * (length * ArmStretch);
            ArmSolver.Reach(upperArm, foreArm, hand, Vector3.Lerp(hand.position, upperArm.position + reach, armWeight));
            hand.rotation = Quaternion.Slerp(hand.rotation, grip, armWeight);
        }

        private float ClampArm(float turn)
        {
            float middle = (armTurn.x + armTurn.y) * 0.5f;
            return Mathf.Clamp(middle + Mathf.DeltaAngle(middle, turn), armTurn.x, armTurn.y);
        }

        /// <summary>How far to the right and up a direction is, seen from the body, in degrees.</summary>
        private Vector2 AnglesTo(Vector3 direction)
        {
            Vector3 local = transform.InverseTransformDirection(direction);
            float level = new Vector2(local.x, local.z).magnitude;
            return new Vector2(Mathf.Atan2(local.x, local.z), Mathf.Atan2(local.y, level)) * Mathf.Rad2Deg;
        }

        private static float Ease(float speed)
        {
            return 1f - Mathf.Exp(-speed * Time.deltaTime);
        }
    }
}
