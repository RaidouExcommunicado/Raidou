using Raidou.Core;
using Raidou.Scares;
using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>
    /// The robot that raised Gabe, and the first house rule: no running indoors.
    /// Blind, faster than the player, and hunts by sound. Running and walking give the player away; sneaking and standing still do not.
    /// It heads for where a moving player is going to be, goes quiet to listen, and learns not to trust thrown objects.
    /// </summary>
    public class NannyAI : Creature
    {
        private const float CheckInterval = 0.1f;
        private const float WalkingSpeed = 1.5f;
        private const float RunningSpeed = 12f;
        private const float MinAirTime = 0.25f;
        private const float StreakBreak = 0.6f;

        private enum State { Patrol, Investigate, WindUp, Charge, Search }

        [Header("Hearing (distance in units)")]
        [SerializeField] private float walkRadius = 34f;
        [SerializeField] private float runRadius = 85f;
        [SerializeField] private float landingRadius = 60f;
        [Tooltip("While it stands listening, it hears even a sneaking player this close.")]
        [SerializeField] private float listeningRadius = 7f;
        [Tooltip("A sound this close makes it charge at once.")]
        [SerializeField] private float chargeRadius = 28f;
        [Tooltip("Seconds of steady noise from farther away before it charges.")]
        [SerializeField] private float patience = 0.7f;
        [Tooltip("After this many thrown objects it goes for the thrower instead.")]
        [SerializeField] private int foolableTimes = 2;

        [Header("Movement")]
        [SerializeField] private Transform[] patrolPoints;
        [SerializeField] private float patrolSpeed = 5f;
        [SerializeField] private float investigateSpeed = 10f;
        [SerializeField] private float chargeSpeed = 22f;
        [SerializeField] private float windUpTime = 0.45f;
        [SerializeField] private float searchTime = 5f;
        [SerializeField] private float reach = 3.2f;

        [Header("Sound")]
        [SerializeField] private AudioClip shriek;
        [SerializeField] private AudioClip hush;

        private State state;
        private Vector3 target;
        private float stateTime;
        private float nextCheck;
        private float airTime;
        private float lastHeard = float.NegativeInfinity;
        private float streakStart;
        private int patrolIndex;
        private int timesFooled;

        public override bool IsHunting => state == State.Charge || state == State.WindUp;

        protected override void OnEnable()
        {
            base.OnEnable();
            Noise.Heard += HearNoise;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            Noise.Heard -= HearNoise;
        }

        private void Start()
        {
            Enter(State.Patrol);
        }

        private void Update()
        {
            if (JumpscareCamera.IsPlayerCaught)
            {
                return;
            }

            stateTime += Time.deltaTime;
            airTime = Player.IsGrounded ? airTime : airTime + Time.deltaTime;

            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + CheckInterval;
                ListenForPlayer();
            }

            Act();
            TryCatch(reach);
        }

        private void ListenForPlayer()
        {
            float distance = DistanceToPlayer;
            if (distance <= PlayerLoudness(distance))
            {
                HearPlayer(distance);
            }

            if (Player.IsGrounded)
            {
                airTime = 0f;
            }
        }

        /// <summary>How far away the player can be heard right now.</summary>
        private float PlayerLoudness(float distance)
        {
            if (!Player.IsGrounded)
            {
                return 0f;
            }

            if (airTime > MinAirTime)
            {
                return landingRadius;
            }

            if (Player.IsCrouching)
            {
                bool isListening = state == State.Search && Player.Speed > WalkingSpeed;
                return isListening ? listeningRadius : 0f;
            }

            if (Player.Speed > RunningSpeed)
            {
                return runRadius;
            }

            return Player.Speed > WalkingSpeed ? walkRadius : 0f;
        }

        private void HearPlayer(float distance)
        {
            if (Time.time - lastHeard > StreakBreak)
            {
                streakStart = Time.time;
            }

            lastHeard = Time.time;

            // Aim for where the footsteps are heading, not where they are.
            float lead = Mathf.Clamp(distance / chargeSpeed, 0f, 1f);
            Vector3 ahead = PlayerPosition + new Vector3(Player.Velocity.x, 0f, Player.Velocity.z) * lead;

            bool isSure = distance <= chargeRadius || Time.time - streakStart >= patience;
            if (IsHunting)
            {
                target = ahead;
            }
            else if (isSure)
            {
                target = ahead;
                Enter(State.WindUp);
            }
            else
            {
                target = PlayerPosition;
                Enter(State.Investigate);
            }
        }

        private void HearNoise(NoiseInfo noise)
        {
            if (FlatDistance(transform.position, noise.Position) > noise.Radius || !TryFindGround(noise.Position, out _))
            {
                return;
            }

            bool isThrown = noise.ThrownFrom.HasValue;
            bool isFooled = !isThrown || timesFooled < foolableTimes;
            if (isThrown)
            {
                timesFooled++;
            }

            target = isFooled ? noise.Position : noise.ThrownFrom.Value;
            if (state != State.Charge && state != State.WindUp)
            {
                Enter(State.WindUp);
            }
        }

        private void Act()
        {
            switch (state)
            {
                case State.Patrol:
                    if (HasArrived())
                    {
                        patrolIndex = (patrolIndex + 1) % patrolPoints.Length;
                        GoTo(patrolPoints[patrolIndex].position, patrolSpeed);
                    }

                    break;

                case State.Investigate:
                    GoTo(target, investigateSpeed);
                    if (HasArrived() && stateTime > CheckInterval)
                    {
                        Enter(State.Search);
                    }

                    break;

                case State.WindUp:
                    TurnTowards(target, 540f);
                    if (stateTime >= windUpTime)
                    {
                        Enter(State.Charge);
                    }

                    break;

                case State.Charge:
                    GoTo(target, chargeSpeed);
                    if (HasArrived() && stateTime > CheckInterval)
                    {
                        Enter(State.Search);
                    }

                    break;

                case State.Search:
                    transform.Rotate(0f, Mathf.Sin(stateTime * 1.7f) * 55f * Time.deltaTime, 0f);
                    if (stateTime >= searchTime)
                    {
                        Enter(State.Patrol);
                    }

                    break;
            }
        }

        private void Enter(State next)
        {
            state = next;
            stateTime = 0f;

            // The clicking stops when it is listening. Silence means danger.
            SetVoice(next == State.Patrol || next == State.Investigate);
            Rig.Reach = next == State.Patrol ? 0.35f : next == State.Search ? 0.1f : 1f;
            Rig.JawOpen = next == State.WindUp || next == State.Charge ? 1f : 0f;
            Rig.LookTarget = next == State.Patrol || next == State.Search ? null : target;

            switch (next)
            {
                case State.Patrol:
                    GoTo(patrolPoints[patrolIndex].position, patrolSpeed);
                    break;
                case State.WindUp:
                    StandStill();
                    Sound.Play(shriek, transform.position, 0.9f, Random.Range(0.92f, 1.08f));
                    break;
                case State.Search:
                    StandStill();
                    Sound.Play(hush, transform.position, 0.8f);
                    break;
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, walkRadius);
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, chargeRadius);
        }
    }
}
