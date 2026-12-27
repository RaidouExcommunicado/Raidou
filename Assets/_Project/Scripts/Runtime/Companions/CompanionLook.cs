using Raidou.Core;
using Raidou.Enemies;
using Raidou.Player;
using UnityEngine;

namespace Raidou.Companions
{
    /// <summary>How the companion moves and feels: the animation, the face, where they look, what the hands do, and the voice.</summary>
    [DefaultExecutionOrder(-10)]
    public class CompanionLook : MonoBehaviour
    {
        private const float DampTime = 0.08f;
        private const float FullWeight = 100f;
        private const float MaxHeadTurn = 85f;
        private const float HeadSpeed = 8f;
        private const float GlanceAngle = 50f;
        private const float PointHeight = 0.2f;

        private static readonly int PoseId = Animator.StringToHash("pose");
        private static readonly int SpeedId = Animator.StringToHash("speed");
        private static readonly int MoveRateId = Animator.StringToHash("moveRate");
        private static readonly int LegsId = Animator.StringToHash("legs");
        private static readonly int UseId = Animator.StringToHash("use");

        [SerializeField] private Animator animator;
        [SerializeField] private ArmReach arms;
        [SerializeField] private SkinnedMeshRenderer face;
        [SerializeField] private Transform neck;
        [SerializeField] private Transform head;
        [Tooltip("How high above the feet the hands hold a rope, as in the swing animation.")]
        [SerializeField] private float ropeHandHeight = 2.85f;

        [Header("Feelings")]
        [Tooltip("How close an enemy has to be before it shows.")]
        [SerializeField] private float fearDistance = 45f;
        [Tooltip("How close the player has to be to be looked at.")]
        [SerializeField] private float interestDistance = 14f;
        [SerializeField] private float blinkTime = 0.16f;
        [Tooltip("Shortest and longest time between two blinks.")]
        [SerializeField] private Vector2 blinkPause = new Vector2(1.5f, 5f);

        [Header("Voice")]
        [SerializeField] private AudioClip[] answers;
        [SerializeField] private AudioClip gasp;
        [SerializeField] private AudioClip strain;

        private Companion companion;
        private PlayerFace playerFace;
        private Vector2 headAngles;
        private Vector3 lookTarget;
        private Vector3 pointTarget;
        private int blinkShape;
        private int fearShape;
        private float lookUntil;
        private float pointUntil;
        private float nextBlink;
        private float nextGlance;
        private float glance;
        private bool wasAfraid;

        /// <summary>From 0 (calm) to 1 (terrified).</summary>
        public float Fear { get; private set; }
        public float RopeHandHeight => ropeHandHeight;

        private void Awake()
        {
            companion = GetComponent<Companion>();
            blinkShape = face.sharedMesh.GetBlendShapeIndex("Blink");
            fearShape = face.sharedMesh.GetBlendShapeIndex("Fear");
            nextBlink = Time.time + blinkPause.x;
        }

        private void Start()
        {
            playerFace = companion.Player.GetComponent<PlayerFace>();
        }

        private void Update()
        {
            Feel();
            Blink();
            if (Time.time < pointUntil)
            {
                bool isRight = Vector3.Dot(transform.right, pointTarget - transform.position) > 0f;
                Vector3 shoulder = arms.Shoulder(isRight);
                Vector3 way = (pointTarget - shoulder).normalized + Vector3.up * PointHeight;
                arms.Reach(isRight, shoulder + way * 3f);
            }
        }

        private void LateUpdate()
        {
            animator.SetInteger(PoseId, (int)companion.Pose);
            animator.SetFloat(SpeedId, companion.Speed, DampTime, Time.deltaTime);
            animator.SetFloat(MoveRateId, Mathf.Clamp01(companion.Velocity.magnitude / 4f));
            animator.SetFloat(LegsId, Mathf.Clamp(Vector3.Dot(companion.Velocity, transform.forward) * 0.12f, -1f, 1f), DampTime, Time.deltaTime);
            TurnHead();
        }

        /// <summary>Looks at something for a while.</summary>
        public void LookAt(Vector3 place, float duration)
        {
            lookTarget = place;
            lookUntil = Time.time + duration;
        }

        /// <summary>Stretches out an arm toward something, and looks at it.</summary>
        public void PointAt(Vector3 place, float duration)
        {
            pointTarget = place;
            pointUntil = Time.time + duration;
            LookAt(place, duration);
        }

        /// <summary>Call every frame while this hand is held.</summary>
        public void HoldAt(bool isRight, Vector3 place)
        {
            arms.Reach(isRight, place);
        }

        /// <summary>Call every frame while both hands reach for something.</summary>
        public void ReachFor(Vector3 place)
        {
            arms.Reach(true, place);
            arms.Reach(false, place);
        }

        public Vector3 Shoulder(bool isRight)
        {
            return arms.Shoulder(isRight);
        }

        /// <summary>Works a lever or a latch.</summary>
        public void Use()
        {
            animator.SetTrigger(UseId);
        }

        /// <summary>A small sound back when the player calls.</summary>
        public void Answer()
        {
            LookAt(companion.Player.transform.position + Vector3.up * 3f, 2f);
            Say(answers.Length > 0 ? answers[Random.Range(0, answers.Length)] : null);
        }

        public void Gasp()
        {
            Say(gasp);
        }

        /// <summary>The sound of lifting, jumping or pulling hard.</summary>
        public void Strain()
        {
            Say(strain);
        }

        private void Say(AudioClip clip)
        {
            Sound.Play(clip, head.position, companion.Player.IsCrouching ? 0.45f : 0.9f, Random.Range(0.96f, 1.06f));
        }

        private void Feel()
        {
            float danger = Threat.Measure(transform.position, fearDistance);
            danger = Mathf.Max(danger, playerFace.Fear * 0.9f);
            if (companion.IsHoldingHands)
            {
                danger *= 0.5f; // Not alone.
            }

            Fear = Mathf.MoveTowards(Fear, danger, Time.deltaTime * 2.5f);
            bool isAfraid = Fear > 0.55f;
            if (isAfraid && !wasAfraid)
            {
                Gasp();
            }

            wasAfraid = isAfraid || (wasAfraid && Fear > 0.2f);
        }

        private void Blink()
        {
            float blink = Mathf.Clamp01(1f - Mathf.Abs((Time.time - nextBlink) / blinkTime * 2f - 1f));
            if (Time.time > nextBlink + blinkTime)
            {
                nextBlink = Time.time + Random.Range(blinkPause.x, blinkPause.y) * (1f + Fear);
            }

            face.SetBlendShapeWeight(blinkShape, blink * FullWeight);
            face.SetBlendShapeWeight(fearShape, Fear * (1f - blink) * FullWeight);
        }

        private void TurnHead()
        {
            Vector2 animated = AnglesTo(head.forward);
            Vector2 wanted = FindInterest(animated);
            headAngles = Vector2.Lerp(headAngles, wanted, 1f - Mathf.Exp(-HeadSpeed * Time.deltaTime));

            Vector2 change = headAngles - animated;
            neck.rotation = Quaternion.AngleAxis(change.x * 0.35f, Vector3.up) * neck.rotation;
            head.rotation = Quaternion.AngleAxis(change.x * 0.65f, Vector3.up) * head.rotation;
            head.rotation = Quaternion.AngleAxis(-change.y, Quaternion.AngleAxis(headAngles.x, Vector3.up) * transform.right) * head.rotation;
        }

        private Vector2 FindInterest(Vector2 animated)
        {
            Vector3 player = companion.Player.transform.position + Vector3.up * 3f;
            Vector3 target;
            if (Time.time < lookUntil)
            {
                target = lookTarget;
            }
            else if (Threat.TryFindNearest(transform.position, fearDistance, out Vector3 danger))
            {
                target = danger + Vector3.up * 4f;
            }
            else if (companion.Speed < 1f && Vector3.Distance(player, head.position) < interestDistance && Mathf.Abs(glance) < GlanceAngle * 0.4f)
            {
                target = player;
            }
            else
            {
                return LookAround(animated);
            }

            Vector2 wanted = AnglesTo(target - head.position);
            LookAround(animated);
            return new Vector2(Mathf.Clamp(wanted.x, -MaxHeadTurn, MaxHeadTurn), Mathf.Clamp(wanted.y, -35f, 45f));
        }

        private Vector2 LookAround(Vector2 animated)
        {
            if (Time.time > nextGlance)
            {
                nextGlance = Time.time + Random.Range(1.2f, 3.5f);
                glance = Random.Range(-GlanceAngle, GlanceAngle);
            }

            return companion.Speed > 1f ? animated : new Vector2(glance, animated.y);
        }

        private Vector2 AnglesTo(Vector3 direction)
        {
            Vector3 local = transform.InverseTransformDirection(direction);
            float level = new Vector2(local.x, local.z).magnitude;
            return new Vector2(Mathf.Atan2(local.x, local.z), Mathf.Atan2(local.y, level)) * Mathf.Rad2Deg;
        }
    }
}
