using System.Collections;
using Raidou.Companions;
using Raidou.Core;
using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// What the player does together with a <see cref="Companion"/>: calls them, holds their hand, is lifted and caught by them,
    /// pulls them up and works at things that need two.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInput), typeof(PlayerController))]
    public class PlayerTeamwork : MonoBehaviour
    {
        private const float StepInTime = 0.22f;
        private const float StraightAhead = 1f;
        private const float PullUpTime = 0.5f;
        private const float RiseShare = 0.6f;
        private const float SettleSpeed = 14f;

        [Header("Calling")]
        [Tooltip("How far enemies hear a call. Whispering while sneaking is silent.")]
        [SerializeField] private float callNoise = 35f;
        [SerializeField] private float callPause = 0.8f;
        [SerializeField] private AudioClip[] callSounds;
        [SerializeField] private AudioClip whisperSound;

        [Header("Hands")]
        [Tooltip("How close the companion has to be to take their hand.")]
        [SerializeField] private float handReach = 5.5f;
        [SerializeField] private ArmReach arms;
        [SerializeField] private AudioClip takeHandSound;

        private CharacterController controller;
        private PlayerInput input;
        private PlayerController player;
        private PlayerHands hands;
        private PlayerSwinging swinging;
        private Flashlight flashlight;
        private IEnumerator move;
        private float nextCall;
        private bool wantsHand;

        /// <summary>Whoever came along, or null before the two have met.</summary>
        public Companion Partner { get; set; }
        /// <summary>True while a lift, a catch or a shared task moves the player.</summary>
        public bool IsBusy => move != null;
        /// <summary>True while the player stands at something and works on it with both hands.</summary>
        public bool IsWorking { get; private set; }
        public bool IsHoldingHands { get; private set; }
        /// <summary>1 if the companion walks on the player's right, -1 on the left.</summary>
        public float HandSide { get; private set; } = -1f;
        public Vector3 HandShoulder => arms.Shoulder(HandSide > 0f);
        public BodyPose Pose { get; private set; }
        public SwingRope Rope => swinging.Rope;
        public float LastCall { get; private set; } = float.NegativeInfinity;
        /// <summary>True in the frame the player asks for help with grab or jump.</summary>
        public bool AsksForHelp => !IsBusy && !hands.IsHolding && (input.JumpPressed || (input.GrabPressed && player.IsGrounded));

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInput>();
            player = GetComponent<PlayerController>();
            hands = GetComponent<PlayerHands>();
            swinging = GetComponent<PlayerSwinging>();
            flashlight = GetComponent<Flashlight>();
        }

        /// <summary>Runs teamwork for this frame. Returns true while it moves the player.</summary>
        public bool Tick()
        {
            if (input.CallPressed && Time.time > nextCall)
            {
                Call();
            }

            UpdateHand();
            if (move != null && !move.MoveNext())
            {
                move = null;
                IsWorking = false;
            }

            return IsBusy;
        }

        /// <summary>Stops everything, for example because the player was put back somewhere.</summary>
        public void Stop()
        {
            move = null;
            IsWorking = false;
            wantsHand = false;
            LetGoOfHand();
        }

        /// <summary>Offers a hand to the companion. Returns true if they take it.</summary>
        public bool OfferHand()
        {
            Companion other = Companion.Current;
            bool isInReach = other != null && !IsBusy && player.IsGrounded && Vector3.Distance(transform.position, other.transform.position) < handReach;
            if (!isInReach || !other.TakeHand())
            {
                return false;
            }

            // Someone straight ahead goes to the side of the camera, where they stay in view. The right hand holds the flashlight.
            float across = Vector3.Dot(transform.right, other.transform.position - transform.position);
            bool isOnRight = Mathf.Abs(across) < StraightAhead ? Vector3.Dot(transform.right, Camera.main.transform.forward) < 0f : across > 0f;
            HandSide = isOnRight && !flashlight.IsInHand ? 1f : -1f;
            IsHoldingHands = wantsHand = true;
            Sound.Play(takeHandSound, transform.position, 0.6f);
            return true;
        }

        /// <summary>Call every frame with the place where the two hands meet.</summary>
        public void HoldAt(Vector3 place)
        {
            arms.Reach(HandSide > 0f, place);
        }

        /// <summary>Call every frame while both hands reach for something.</summary>
        public void ReachFor(Vector3 place)
        {
            arms.Reach(true, place);
            arms.Reach(false, place);
        }

        /// <summary>The companion lifts the player from their hands onto something high.</summary>
        /// <param name="step">Where the feet are in the companion's hands.</param>
        /// <param name="hang">Where the feet hang below the edge.</param>
        /// <param name="stand">Where the player ends up.</param>
        public void RideUp(Vector3 step, Vector3 hang, Vector3 stand, float liftTime)
        {
            StartMove(BeLifted(step, hang, stand, liftTime));
        }

        /// <summary>The companion catches the player in the air and pulls them up.</summary>
        public void BeCaught(Vector3 hang, Vector3 stand, float dangleTime)
        {
            StartMove(BePulledUp(hang, stand, dangleTime));
        }

        /// <summary>The player kneels here and holds out the hands until <see cref="Release"/>.</summary>
        public void KneelAt(Vector3 place, Vector3 facing)
        {
            StartMove(Stay(place, facing, BodyPose.Reach, false));
        }

        /// <summary>The player works here for as long as grab is held.</summary>
        public void WorkAt(Vector3 place, Vector3 facing)
        {
            StartMove(Stay(place, facing, BodyPose.Move, true));
            IsWorking = true;
        }

        /// <summary>Bends down or stands up, along with whatever is being worked at.</summary>
        public void SetWorkPose(BodyPose pose)
        {
            Pose = pose;
        }

        /// <summary>Ends kneeling or working.</summary>
        public void Release()
        {
            move = null;
            IsWorking = false;
        }

        private void Call()
        {
            nextCall = Time.time + callPause;
            LastCall = Time.time;
            if (player.IsCrouching)
            {
                Sound.Play(whisperSound, transform.position, 0.7f);
            }
            else
            {
                Sound.Play(callSounds.Length > 0 ? callSounds[Random.Range(0, callSounds.Length)] : null, transform.position);
                Noise.Make(transform.position, callNoise);
            }

            if (Partner != null)
            {
                Partner.Hear();
            }
        }

        private void UpdateHand()
        {
            wantsHand &= input.GrabHeld;
            bool canHold = wantsHand && player.IsGrounded && !IsBusy && !hands.IsHolding && !player.IsHanging;
            if (IsHoldingHands && (!canHold || !Partner.IsHoldingHands))
            {
                LetGoOfHand();
            }
            else if (!IsHoldingHands && canHold)
            {
                OfferHand(); // Again after a jump.
            }
        }

        private void LetGoOfHand()
        {
            if (IsHoldingHands)
            {
                IsHoldingHands = false;
                Partner.LetGoOfHand();
            }
        }

        private void StartMove(IEnumerator next)
        {
            IsWorking = false;
            wantsHand = false;
            LetGoOfHand();
            move = next;
        }

        private IEnumerator BeLifted(Vector3 step, Vector3 hang, Vector3 stand, float liftTime)
        {
            Vector3 forward = Flat(stand - hang);
            Pose = BodyPose.Crouch;
            controller.enabled = false;
            Vector3 start = transform.position;
            for (float time = 0f; time < StepInTime; time += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(start, step, Mathf.SmoothStep(0f, 1f, time / StepInTime));
                TurnTo(forward);
                yield return null;
            }

            Pose = BodyPose.Air;
            for (float time = 0f; time < liftTime; time += Time.deltaTime)
            {
                float rise = 1f - Mathf.Pow(1f - time / liftTime, 2f);
                transform.position = Vector3.Lerp(step, hang, rise);
                TurnTo(forward);
                yield return null;
            }

            for (IEnumerator climb = ClimbUp(hang, stand); climb.MoveNext();)
            {
                yield return null;
            }
        }

        private IEnumerator BePulledUp(Vector3 hang, Vector3 stand, float dangleTime)
        {
            Vector3 forward = Flat(stand - hang);
            Pose = BodyPose.Hang;
            controller.enabled = false;
            for (float time = 0f; time < dangleTime; time += Time.deltaTime)
            {
                transform.position = Vector3.Lerp(transform.position, hang, 1f - Mathf.Exp(-SettleSpeed * Time.deltaTime));
                TurnTo(forward);
                yield return null;
            }

            for (IEnumerator climb = ClimbUp(transform.position, stand); climb.MoveNext();)
            {
                yield return null;
            }
        }

        /// <summary>Up past the edge first, then forward onto it.</summary>
        private IEnumerator ClimbUp(Vector3 from, Vector3 stand)
        {
            Pose = BodyPose.Climb;
            for (float time = 0f; time < PullUpTime; time += Time.deltaTime)
            {
                float progress = time / PullUpTime;
                Vector3 position = Vector3.Lerp(from, stand, Mathf.SmoothStep(0f, 1f, (progress - RiseShare) / (1f - RiseShare)));
                position.y = Mathf.Lerp(from.y, stand.y, Mathf.SmoothStep(0f, 1f, progress / RiseShare));
                transform.position = position;
                yield return null;
            }

            transform.position = stand;
            Physics.SyncTransforms();
            controller.enabled = true;
        }

        private IEnumerator Stay(Vector3 place, Vector3 facing, BodyPose pose, bool needsGrab)
        {
            Pose = pose;
            while (!needsGrab || input.GrabHeld)
            {
                Vector3 gap = place - transform.position;
                gap.y = 0f;
                controller.Move(Vector3.ClampMagnitude(gap, SettleSpeed * Time.deltaTime) + Vector3.down * Time.deltaTime);
                TurnTo(facing);
                yield return null;
            }
        }

        private void TurnTo(Vector3 direction)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-SettleSpeed * Time.deltaTime));
        }

        private static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction.normalized;
        }
    }
}
