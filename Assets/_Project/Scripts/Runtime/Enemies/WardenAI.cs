using Raidou.Core;
using Raidou.Interaction;
using Raidou.Scares;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>
    /// The robot at the gates, and the third house rule: nobody goes outside.
    /// Too big to fight and too fast to outrun in a straight line, but it cannot turn once it charges:
    /// it crashes into whatever is behind the player. After every miss it aims more at where the player is running.
    /// </summary>
    public class WardenAI : Creature
    {
        private const float ChestHeight = 6.5f;
        private const float StepHeight = 0.6f;
        private const float RecoilTime = 0.35f;
        private const float RecoilDistance = 5f;
        private const float LandingSearchDistance = 30f;
        private const float LeapHeight = 5f;
        private const int IgnoreRaycastLayer = 2;
        private const float StompDust = 0.35f;
        private const float CrashDust = 0.8f;

        private enum State { Idle, Stalk, WindUp, Charge, Stunned, Chase, Smash, Leap }

        [Header("Stalk")]
        [SerializeField] private float stalkSpeed = 10f;
        [SerializeField] private float reach = 5.4f;

        [Header("Charge")]
        [SerializeField] private float chargeDistance = 75f;
        [Tooltip("It never charges from closer than this, because nobody could dodge that.")]
        [SerializeField] private float minChargeDistance = 19f;
        [SerializeField] private float timeBetweenCharges = 1.1f;
        [SerializeField] private float windUpTime = 1f;
        [Tooltip("It stops aiming this long before it charges. This is the moment to dodge.")]
        [SerializeField] private float commitTime = 0.36f;
        [SerializeField] private float chargeSpeed = 40f;
        [SerializeField] private float longestCharge = 120f;
        [SerializeField] private float bodyRadius = 3f;
        [Tooltip("How much better it predicts the player after each miss.")]
        [Range(0f, 1f)]
        [SerializeField] private float learningPerMiss = 0.35f;

        [Header("Stunned")]
        [SerializeField] private float wallStunTime = 2.4f;
        [SerializeField] private float breakStunTime = 3.4f;
        [SerializeField] private float skidTime = 0.9f;

        [Header("Chase")]
        [SerializeField] private float chaseSpeed = 16.3f;
        [Tooltip("Used when the player is far ahead, so the chase stays close.")]
        [SerializeField] private float catchUpSpeed = 27f;
        [SerializeField] private float catchUpDistance = 29f;
        [SerializeField] private float smashTime = 0.8f;

        [Header("Sound")]
        [SerializeField] private AudioClip roar;
        [SerializeField] private AudioClip step;
        [SerializeField] private AudioClip crash;

        private State state;
        private float stateTime;
        private float stunTime;
        private float speed;
        private float nextCharge;
        private float travelled;
        private int misses;
        private bool isChasing;
        private Vector3 direction;
        private Vector3 leapStart;
        private Vector3 leapEnd;
        private Collider obstacle;

        public bool IsActive => gameObject.activeSelf;
        public override bool IsHunting => state != State.Idle && state != State.Stunned;

        protected override void Awake()
        {
            base.Awake();
            Agent.enabled = false;
            Rig.Stepped += StompIfWalking;
        }

        private void Update()
        {
            if (JumpscareCamera.IsPlayerCaught)
            {
                return;
            }

            stateTime += Time.deltaTime;
            switch (state)
            {
                case State.Stalk:
                    Stalk();
                    break;
                case State.WindUp:
                    WindUp();
                    break;
                case State.Charge:
                    Charge();
                    break;
                case State.Stunned:
                    Recover();
                    break;
                case State.Chase:
                    RunAfterPlayer();
                    break;
                case State.Smash:
                    Smash();
                    break;
                case State.Leap:
                    Leap();
                    break;
            }
        }

        public void Appear(Transform place)
        {
            gameObject.SetActive(true);
            transform.SetPositionAndRotation(place.position, place.rotation);
            Rig.ResetMotion();
            Enter(State.Idle);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        public void Roar()
        {
            Rig.JawOpen = 1f;
            Rig.Raise = 0.6f;
            Sound.Play(roar, transform.position, 1f, Random.Range(0.94f, 1.05f));
            CameraShake.Shake(0.45f);
        }

        /// <summary>Stalks the player around a room, waiting for a chance to charge.</summary>
        public void Hunt()
        {
            isChasing = false;
            nextCharge = Time.time;
            Enter(State.Stalk);
        }

        /// <summary>Runs straight after the player, through or over anything in the way.</summary>
        public void Chase()
        {
            isChasing = true;
            if (state == State.Idle || state == State.Stalk || state == State.WindUp)
            {
                Enter(State.Chase);
            }
        }

        /// <summary>Something heavy came down on it. It reels back to the given place.</summary>
        public void KnockBack(Vector3 place)
        {
            transform.position = place;
            Sound.Play(crash, transform.position);
            CameraShake.Shake(0.8f);
            Stun(skidTime);
        }

        private void Stalk()
        {
            if (TryCatch(reach))
            {
                return;
            }

            // Head the player off instead of trailing behind.
            float lead = Mathf.Clamp(DistanceToPlayer / stalkSpeed, 0f, 1.5f);
            GoTo(PlayerPosition + PlayerHeading * lead, stalkSpeed);
            Rig.LookTarget = PlayerPosition + Vector3.up * 3f;

            bool isInRange = DistanceToPlayer >= minChargeDistance && DistanceToPlayer <= chargeDistance;
            if (Time.time >= nextCharge && isInRange && HasClearRun())
            {
                Enter(State.WindUp);
            }
        }

        private void WindUp()
        {
            if (stateTime < windUpTime - commitTime)
            {
                float cleverness = Mathf.Min(1f, misses * learningPerMiss);
                float lead = DistanceToPlayer / chargeSpeed + commitTime;
                Vector3 aim = PlayerPosition + PlayerHeading * (lead * cleverness);
                TurnTowards(aim, 260f);
                direction = transform.forward;
            }
            else if (stateTime >= windUpTime)
            {
                Enter(State.Charge);
            }

            TryCatch(reach * 0.8f);
        }

        private void Charge()
        {
            float distance = chargeSpeed * Mathf.Clamp01(0.35f + stateTime * 4f) * Time.deltaTime;
            if (IsBlocked(distance, out RaycastHit hit))
            {
                Crash(hit.collider);
                return;
            }

            transform.position += direction * distance;
            travelled += distance;
            if (TryCatch(reach))
            {
                return;
            }

            if (travelled >= longestCharge)
            {
                Stun(skidTime);
            }
        }

        private void Crash(Collider wall)
        {
            misses++;

            // An invisible barrier only stops it. Real walls hurt.
            if (wall.gameObject.layer == IgnoreRaycastLayer)
            {
                Stun(skidTime);
                return;
            }

            Breakable breakable = wall.GetComponentInParent<Breakable>();
            bool isBroken = false;
            if (breakable != null)
            {
                isBroken = breakable.Hit(direction);
            }
            else
            {
                Sound.Play(crash, transform.position);
                CameraShake.Shake(0.85f);
                DustPuffs.Kick(transform.position, CrashDust);
            }

            Stun(isBroken ? breakStunTime : wallStunTime);
        }

        private void Stun(float time)
        {
            stunTime = time;
            Enter(State.Stunned);
        }

        private void Recover()
        {
            // Stagger back from the wall first, which also clears the way past it.
            if (stateTime < RecoilTime && stunTime > skidTime)
            {
                transform.position -= direction * (RecoilDistance / RecoilTime * Time.deltaTime);
            }

            if (stateTime >= stunTime)
            {
                nextCharge = Time.time + timeBetweenCharges;
                Enter(isChasing ? State.Chase : State.Stalk);
            }
        }

        private void RunAfterPlayer()
        {
            if (TryCatch(reach))
            {
                return;
            }

            float topSpeed = DistanceToPlayer > catchUpDistance ? catchUpSpeed : chaseSpeed;
            speed = Mathf.MoveTowards(speed, topSpeed, 18f * Time.deltaTime);

            direction = PlayerPosition - transform.position;
            direction.y = 0f;
            direction.Normalize();
            TurnTowards(PlayerPosition, 240f);
            Rig.LookTarget = PlayerPosition + Vector3.up * 3f;

            float distance = speed * Time.deltaTime;
            if (IsBlocked(distance + 1f, out RaycastHit hit))
            {
                obstacle = hit.collider;
                Enter(State.Smash);
            }
            else if (!HasGround(transform.position + direction * bodyRadius))
            {
                JumpAcross();
            }
            else
            {
                transform.position += direction * distance;
            }
        }

        private void Smash()
        {
            if (stateTime < smashTime)
            {
                return;
            }

            Breakable breakable = obstacle.GetComponentInParent<Breakable>();
            if (breakable != null)
            {
                breakable.Hit(direction);
            }
            else
            {
                Sound.Play(crash, transform.position, 0.8f, Random.Range(0.85f, 1.1f));
                CameraShake.Shake(0.5f);
            }

            bool isCleared = breakable != null && breakable.IsBroken;
            Enter(isCleared || !IsBlocked(1f, out _) ? State.Chase : State.Smash);
        }

        private void JumpAcross()
        {
            for (float ahead = bodyRadius + 1f; ahead < LandingSearchDistance; ahead += 1f)
            {
                if (HasGround(transform.position + direction * ahead))
                {
                    leapStart = transform.position;
                    leapEnd = transform.position + direction * (ahead + bodyRadius);
                    Enter(State.Leap);
                    return;
                }
            }
        }

        private void Leap()
        {
            float duration = Vector3.Distance(leapStart, leapEnd) / (chaseSpeed * 1.15f);
            float progress = Mathf.Clamp01(stateTime / duration);
            transform.position = Vector3.Lerp(leapStart, leapEnd, progress) + Vector3.up * (Mathf.Sin(progress * Mathf.PI) * LeapHeight);

            if (progress >= 1f)
            {
                Sound.Play(crash, transform.position, 0.7f, 0.8f);
                CameraShake.Shake(0.6f);
                DustPuffs.Kick(transform.position, CrashDust);
                Enter(State.Chase);
            }
        }

        private Vector3 PlayerHeading => new Vector3(Player.Velocity.x, 0f, Player.Velocity.z);

        private bool HasClearRun()
        {
            Vector3 toPlayer = PlayerPosition - transform.position;
            toPlayer.y = 0f;
            float distance = Mathf.Max(0f, toPlayer.magnitude - bodyRadius);
            return !SweepBody(transform.position, toPlayer.normalized, distance, WallMask, out _);
        }

        private bool IsBlocked(float distance, out RaycastHit hit)
        {
            const float back = 1.5f; // A cast misses anything it already touches, so start a little behind.
            return SweepBody(transform.position - direction * back, direction, distance + back, WallMask | (1 << IgnoreRaycastLayer), out hit);
        }

        private bool SweepBody(Vector3 feet, Vector3 heading, float distance, int mask, out RaycastHit hit)
        {
            Vector3 low = feet + Vector3.up * (bodyRadius + StepHeight);
            Vector3 high = feet + Vector3.up * ChestHeight;
            return Physics.CapsuleCast(low, high, bodyRadius, heading, out hit, distance, mask, QueryTriggerInteraction.Ignore);
        }

        private bool HasGround(Vector3 point)
        {
            return Physics.Raycast(point + Vector3.up * 2f, Vector3.down, 5f, WallMask, QueryTriggerInteraction.Ignore);
        }

        private void StompIfWalking()
        {
            if (state == State.Stalk || state == State.Chase || state == State.Charge)
            {
                Sound.Play(step, transform.position, 0.8f, Random.Range(0.85f, 1.1f));
                CameraShake.Shake(Mathf.Lerp(0.38f, 0.1f, DistanceToPlayer / 60f));
                DustPuffs.Kick(transform.position, StompDust);
            }
        }

        private void Enter(State next)
        {
            state = next;
            stateTime = 0f;

            // It only follows the navigation mesh while stalking. The rest is brute force.
            bool usesAgent = next == State.Stalk;
            if (usesAgent != Agent.enabled)
            {
                if (usesAgent && TryFindGround(transform.position, out Vector3 ground))
                {
                    transform.position = ground;
                }

                Agent.enabled = usesAgent;
            }

            Rig.Slump = next == State.Stunned ? 1f : 0f;
            Rig.Reach = next == State.Charge || next == State.Chase || next == State.Leap ? 1f : 0f;
            Rig.Raise = next == State.WindUp || next == State.Smash ? 1f : 0f;
            Rig.JawOpen = next == State.WindUp || next == State.Charge || next == State.Chase ? 1f : 0.1f;
            Rig.LookTarget = null;
            SetVoice(next == State.Stalk || next == State.Stunned);

            switch (next)
            {
                case State.WindUp:
                    direction = transform.forward;
                    Roar();
                    Rig.Raise = 1f;
                    break;
                case State.Charge:
                    travelled = 0f;
                    break;
                case State.Stunned:
                    speed = 0f;
                    break;
                case State.Smash:
                    speed = 0f;
                    break;
            }
        }
    }
}
