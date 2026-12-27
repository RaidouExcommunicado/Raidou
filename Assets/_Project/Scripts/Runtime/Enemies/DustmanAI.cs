using Raidou.Core;
using Raidou.Interaction;
using Raidou.Player;
using Raidou.Scares;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>
    /// The robot that keeps the bunker clean, and the fifth house rule: keep everything tidy.
    /// It walks up to whatever lies around, takes a deep breath and sucks it in, the player included.
    /// Cover breaks the draught, a firm grip withstands it for a while, and a block thrown into its mouth chokes it.
    /// It learns to swallow: every block buys less time, comes back flying, and makes it pull harder.
    /// </summary>
    [RequireComponent(typeof(DustmanBreath))]
    public class DustmanAI : Creature
    {
        private const float PlayerChest = 2f;
        private const float SpitWatchTime = 1.6f;
        private const float SpitHitDistance = 2.6f;
        private const float MinSpitSpeed = 14f;

        private enum State { Asleep, Walking, WindUp, Inhaling, Exhaling, Choking, Spitting }

        [Header("Walk")]
        [SerializeField] private float walkSpeed = 8f;
        [SerializeField] private float walkTime = 1.8f;
        [SerializeField] private float turnSpeed = 80f;
        [SerializeField] private float reach = 5.5f;
        [Tooltip("It only catches what is in front of it, within this angle to either side.")]
        [SerializeField] private float catchAngle = 75f;

        [Header("Breath")]
        [SerializeField] private float windUpTime = 0.9f;
        [SerializeField] private float inhaleTime = 3.2f;
        [SerializeField] private float exhaleTime = 1.6f;
        [Tooltip("How fast it can turn while it inhales, in degrees per second.")]
        [SerializeField] private float inhaleTurnSpeed = 24f;
        [SerializeField] private float pullDistance = 85f;
        [Tooltip("Half the width of the draught, in degrees.")]
        [SerializeField] private float pullAngle = 50f;
        [Tooltip("Speed of the draught far away and right in front of the mouth. The player runs at 15.")]
        [SerializeField] private Vector2 pullSpeed = new Vector2(9f, 24f);
        [Tooltip("How much stronger it pulls after each block it had to swallow.")]
        [SerializeField] private float angerStrength = 0.2f;

        [Header("Choking on a thrown block")]
        [Tooltip("How long each block chokes it. When the list ends it swallows blocks whole and gets furious instead.")]
        [SerializeField] private float[] chokeTimes = { 5f, 3f, 1.6f };
        [SerializeField] private float blockSpeed = 36f;
        [SerializeField] private float swallowDistance = 4f;
        [SerializeField] private float spitTime = 0.5f;
        [SerializeField] private float spitSpeed = 52f;
        [Tooltip("Sideways and upward speed of a player who gets hit.")]
        [SerializeField] private Vector2 knockback = new Vector2(38f, 19f);

        [Header("Look and sound")]
        [SerializeField] private Transform mouth;
        [SerializeField] private TemperGlow temper;
        [SerializeField] private AudioClip whine;
        [SerializeField] private AudioClip inhale;
        [SerializeField] private AudioClip exhale;
        [SerializeField] private AudioClip choke;
        [SerializeField] private AudioClip spit;
        [SerializeField] private AudioClip gulp;
        [SerializeField] private AudioClip step;

        private readonly Collider[] nearby = new Collider[48];

        private DustmanBreath breath;
        private PlayerGrip grip;
        private Carryable swallowed;
        private Carryable spatOut;
        private State state;
        private float stateTime;
        private float spatAt;
        private int blocksEaten;

        public override bool IsHunting => state != State.Asleep && state != State.Choking;
        public bool IsInhaling => state == State.Inhaling;
        public bool IsChoking => state == State.Choking;
        public int BlocksEaten => blocksEaten;

        private float Strength => 1f + angerStrength * Mathf.Min(blocksEaten, chokeTimes.Length + 1);

        protected override void Awake()
        {
            base.Awake();
            breath = GetComponent<DustmanBreath>();
            grip = Player.GetComponent<PlayerGrip>();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Rig.Stepped += Stomp;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Rig.Stepped -= Stomp;
        }

        private void Start()
        {
            Enter(State.Asleep);
        }

        private void Update()
        {
            if (JumpscareCamera.IsPlayerCaught || Time.deltaTime <= 0f)
            {
                return;
            }

            stateTime += Time.deltaTime;
            Act();
            WatchSpatBlock();

            bool canCatch = state == State.Walking || state == State.WindUp || state == State.Inhaling;
            if (canCatch && AngleTo(PlayerPosition) <= catchAngle)
            {
                TryCatch(reach);
            }
        }

        private void FixedUpdate()
        {
            if (state == State.Inhaling)
            {
                PullBlocks();
            }
        }

        /// <summary>Somebody walked in with dirty shoes.</summary>
        public void Wake()
        {
            if (state == State.Asleep)
            {
                Enter(State.Walking);
            }
        }

        /// <summary>Stops for good, for example when the player has left the room.</summary>
        public void Sleep()
        {
            Enter(State.Asleep);
        }

        private void Act()
        {
            switch (state)
            {
                case State.Walking:
                    TurnTowards(PlayerPosition, turnSpeed);
                    GoTo(PlayerPosition, walkSpeed);
                    AdvanceAfter(walkTime, State.WindUp);
                    break;

                case State.WindUp:
                    TurnTowards(PlayerPosition, turnSpeed);
                    AdvanceAfter(windUpTime, State.Inhaling);
                    break;

                case State.Inhaling:
                    TurnTowards(PlayerPosition, inhaleTurnSpeed);
                    PullPlayer();
                    AdvanceAfter(inhaleTime, State.Exhaling);
                    break;

                case State.Exhaling:
                    AdvanceAfter(exhaleTime, State.Walking);
                    break;

                case State.Choking:
                    AdvanceAfter(chokeTimes[Mathf.Min(blocksEaten, chokeTimes.Length) - 1], State.Spitting);
                    break;

                case State.Spitting:
                    TurnTowards(PlayerPosition, 360f);
                    if (stateTime >= spitTime)
                    {
                        SpitOut();
                        Enter(State.Walking);
                    }

                    break;
            }
        }

        private void AdvanceAfter(float time, State next)
        {
            if (stateTime >= time)
            {
                Enter(next);
            }
        }

        private void PullPlayer()
        {
            Vector3 chest = PlayerPosition + Vector3.up * PlayerChest;
            float speed = DraughtAt(chest);
            if (speed <= 0f)
            {
                return;
            }

            CameraShake.Shake(0.12f + 0.2f * speed / (pullSpeed.y * Strength));
            if (Player.IsHoldingOn)
            {
                grip.Strain(Strength);
                return;
            }

            Vector3 pull = mouth.position - chest;
            pull.y = 0f;
            Player.Drift(pull.normalized * speed);
        }

        /// <summary>How fast the air moves toward the mouth at a point, or 0 behind cover and outside the draught.</summary>
        private float DraughtAt(Vector3 point)
        {
            float distance = FlatDistance(mouth.position, point);
            if (distance > pullDistance || AngleTo(point) > pullAngle ||
                Physics.Linecast(mouth.position, point, WallMask, QueryTriggerInteraction.Ignore))
            {
                return 0f;
            }

            return Mathf.Lerp(pullSpeed.y, pullSpeed.x, distance / pullDistance) * Strength;
        }

        private float AngleTo(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            return Vector3.Angle(transform.forward, direction);
        }

        private void PullBlocks()
        {
            int count = Physics.OverlapSphereNonAlloc(mouth.position, pullDistance * 0.5f, nearby, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (!nearby[i].TryGetComponent(out Carryable block) || !block.WasJustThrown || block == spatOut || DraughtAt(block.transform.position) <= 0f)
                {
                    continue;
                }

                Vector3 toMouth = mouth.position - block.transform.position;
                if (toMouth.magnitude <= swallowDistance)
                {
                    Swallow(block);
                    return;
                }

                block.Fling(toMouth.normalized * blockSpeed);
            }
        }

        private void Swallow(Carryable block)
        {
            blocksEaten++;
            temper.Anger = (float)blocksEaten / (chokeTimes.Length + 1);
            swallowed = block;
            block.gameObject.SetActive(false);
            DustPuffs.Kick(transform.position, 0.6f, transform.forward * 5f);

            if (blocksEaten <= chokeTimes.Length)
            {
                Enter(State.Choking);
                return;
            }

            // It no longer chokes. Down it goes, and the breath goes on, longer than before.
            Sound.Play(gulp, mouth.position);
            SpitOut();
            Enter(State.Inhaling);
        }

        private void SpitOut()
        {
            Vector3 toPlayer = PlayerPosition + Vector3.up * PlayerChest - mouth.position;
            float flightTime = toPlayer.magnitude / spitSpeed;
            Vector3 velocity = toPlayer.normalized * spitSpeed - Physics.gravity * (flightTime * 0.5f);

            swallowed.transform.position = mouth.position + toPlayer.normalized * swallowed.Radius;
            swallowed.gameObject.SetActive(true);
            swallowed.Fling(velocity);
            spatOut = swallowed;
            spatAt = Time.time;
            swallowed = null;

            Sound.Play(spit, mouth.position);
            DustPuffs.Kick(mouth.position, 0.4f, transform.forward * 14f);
        }

        /// <summary>The block it spits back knocks the player over, out of their cover and into the next breath.</summary>
        private void WatchSpatBlock()
        {
            if (spatOut == null)
            {
                return;
            }

            if (Time.time > spatAt + SpitWatchTime || spatOut.Speed < MinSpitSpeed)
            {
                spatOut = null;
                return;
            }

            Vector3 chest = PlayerPosition + Vector3.up * PlayerChest;
            if (Vector3.Distance(spatOut.transform.position, chest) > SpitHitDistance)
            {
                return;
            }

            Vector3 away = chest - mouth.position;
            away.y = 0f;
            Player.LoseGrip();
            Player.Launch(away.normalized * knockback.x + Vector3.up * knockback.y);
            CameraShake.Shake(0.7f);
            DustPuffs.Kick(PlayerPosition, 0.6f);
            Sound.Play(gulp, chest);
            spatOut.Fling(Vector3.up * 6f);
            spatOut = null;
        }

        private void Stomp()
        {
            if (state != State.Walking)
            {
                return;
            }

            Sound.Play(step, transform.position, 0.7f, Random.Range(0.9f, 1.1f));
            DustPuffs.Kick(transform.position, 0.3f);
        }

        private void Enter(State next)
        {
            state = next;
            stateTime = 0f;

            SetVoice(next != State.Choking && next != State.Inhaling);
            Rig.JawOpen = next == State.WindUp ? 0.6f : next == State.Inhaling || next == State.Spitting ? 1f : 0f;
            Rig.Reach = next == State.Inhaling ? 1f : 0f;
            Rig.Slump = next == State.Choking ? 1f : next == State.Exhaling || next == State.Asleep ? 0.35f : 0f;
            breath.Blow(next == State.Inhaling ? -Strength : next == State.Exhaling ? 0.6f : 0f);

            if (next != State.Walking)
            {
                StandStill();
            }

            switch (next)
            {
                case State.WindUp:
                    Sound.Play(whine, mouth.position);
                    break;
                case State.Inhaling:
                    Sound.Play(inhale, mouth.position);
                    break;
                case State.Exhaling:
                    Sound.Play(exhale, mouth.position, 0.8f);
                    break;
                case State.Choking:
                    Sound.Play(choke, mouth.position);
                    CameraShake.Shake(0.4f);
                    break;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, reach);
            Gizmos.color = Color.yellow;
            Gizmos.DrawRay(transform.position, Quaternion.Euler(0f, pullAngle, 0f) * transform.forward * pullDistance);
            Gizmos.DrawRay(transform.position, Quaternion.Euler(0f, -pullAngle, 0f) * transform.forward * pullDistance);
        }
    }
}
