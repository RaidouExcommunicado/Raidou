using System;
using System.Collections;
using Raidou.Interaction;
using Raidou.Player;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Companions
{
    /// <summary>
    /// Another child who comes along. Follows the player's own route, jumps, climbs and swings included, comes when called,
    /// holds hands, lends a hand with heavy things and vines, and goes to every <see cref="HelpSpot"/> that needs two.
    /// Enemies take no notice of them.
    /// </summary>
    [DefaultExecutionOrder(20)] // After the player, whose route is recorded here.
    public class Companion : MonoBehaviour
    {
        private const float ArrivalDistance = 0.5f;
        private const float SmoothTurn = 11f;
        private const float FootSnapSpeed = 14f;
        private const float JumpGravity = 45f;
        private const float ShortcutPause = 0.15f;
        private const int ShortcutSteps = 14;
        private const float TravelBlendTime = 0.25f;
        private const float MaxTravelGap = 3.2f;
        private const float ClimbRate = 1.25f;
        private const float MaxStepUp = 2.2f;
        private const float MaxStepAway = 5f;
        private const float ScreenMargin = 0.05f;
        private const float BodyMiddle = 2f;
        private const float LandingDust = 0.25f;
        private const float SidestepSpace = 0.8f;
        private const float LeapHeight = 4f;
        private const float ScrambleTime = 0.55f;
        private const float LookAhead = 10f;

        private static readonly float[] SidestepAngles = { 0f, 60f, -60f, 110f, -110f };

        private enum State { Waiting, Following, HoldingHands, Travelling, Helping }

        [Tooltip("Waits in a hiding place until the player finds them. Otherwise they arrive together with the player.")]
        [SerializeField] private bool waitsToBeFound;

        [Header("Following")]
        [Tooltip("Starts to walk when the player is this far ahead, and stops this far behind them.")]
        [SerializeField] private Vector2 followDistance = new Vector2(5.6f, 3.8f);
        [Tooltip("How close they come after being called.")]
        [SerializeField] private float calledDistance = 2.7f;
        [SerializeField] private float sneakSpeed = 6f;
        [SerializeField] private float walkSpeed = 9f;
        [SerializeField] private float runSpeed = 17.5f;
        [SerializeField] private float acceleration = 45f;
        [Tooltip("Sits down when nothing happens for this long, in seconds.")]
        [SerializeField] private float timeToSitDown = 9f;
        [Tooltip("Steps aside when the player comes closer than this.")]
        [SerializeField] private float personalSpace = 2.2f;

        [Header("Falling behind")]
        [Tooltip("Further away than this, and out of sight, they catch up by a way of their own.")]
        [SerializeField] private float lostDistance = 42f;
        [Tooltip("How long they wait in front of a closed way before looking for another one, in seconds.")]
        [SerializeField] private float patience = 2.5f;
        [Tooltip("How far and how high they can jump when nothing else helps.")]
        [SerializeField] private Vector2 leapRange = new Vector2(20f, 11f);

        [Header("Holding hands")]
        [Tooltip("Where they walk while holding hands: to the side of the player and behind.")]
        [SerializeField] private Vector2 handOffset = new Vector2(1.3f, 2.1f);
        [SerializeField] private float handHeight = 1.75f;

        [Header("Helping")]
        [Tooltip("How much faster a heavy thing moves with two.")]
        [SerializeField] private float pushHelp = 1.55f;
        [Tooltip("How often they pull at vines that hold the player, in seconds.")]
        [SerializeField] private float vinePullTime = 0.45f;

        private PlayerController player;
        private PlayerTeamwork teamwork;
        private PlayerHands hands;
        private PlayerSnare snare;
        private CompanionLook look;
        private PlayerTrail trail;
        private Camera view;
        private Platform platform;
        private SwingRope rope;

        private State state;
        private Vector3 velocity;
        private Vector3 lastPlayerPosition;
        private Vector3 travelOffset;
        private float travelClock;
        private float travelStart;
        private float nextShortcut;
        private float hurryUntil;
        private float blockedFor;
        private float nextVinePull;
        private float idleSince;
        private int next;
        private bool isWalking;
        private bool isOpenAhead = true;
        private bool isGroundSteady = true;

        /// <summary>The companion who is with the player, if there is one.</summary>
        public static Companion Current { get; private set; }

        public PlayerController Player => player;
        public PlayerTeamwork Teamwork => teamwork;
        public CompanionLook Look => look;
        public bool IsWaiting => state == State.Waiting;
        public bool IsHelping => state == State.Helping;
        public bool IsHoldingHands => state == State.HoldingHands;
        public float Speed => new Vector2(velocity.x, velocity.z).magnitude;
        public Vector3 Velocity => velocity;
        public BodyPose Pose { get; set; }
        /// <summary>True when they would take the player's hand now.</summary>
        public bool IsFree => state == State.Following || (state == State.Waiting && WillTrust);
        /// <summary>Someone who has not joined yet only takes a hand once they trust the player.</summary>
        public bool WillTrust { get; set; }

        /// <summary>Raised when they take the player's hand for the first time.</summary>
        public event Action Joined;

        private void Awake()
        {
            Current = this;
            look = GetComponent<CompanionLook>();
            view = Camera.main;
            GameObject found = GameObject.FindGameObjectWithTag(Core.GameTags.Player);
            player = found.GetComponent<PlayerController>();
            teamwork = found.GetComponent<PlayerTeamwork>();
            hands = found.GetComponent<PlayerHands>();
            snare = found.GetComponent<PlayerSnare>();
            trail = new PlayerTrail(player);
        }

        private void OnDestroy()
        {
            if (Current == this)
            {
                Current = null;
            }
        }

        private IEnumerator Start()
        {
            lastPlayerPosition = player.transform.position;
            trail.Restart();
            if (!waitsToBeFound || CompanionBond.HasMet)
            {
                yield return null; // The player may first be moved to the last checkpoint.
                Join();
                PlaceBeside();
                while (!player.IsGrounded)
                {
                    trail.Restart(); // A level can start with a drop. The companion is down there already.
                    next = 0;
                    yield return null;
                }
            }
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f)
            {
                return;
            }

            WatchPlayer();
            if (state == State.Waiting)
            {
                return;
            }

            RidePlatform();
            if (state == State.Following)
            {
                LookForWork();
            }

            switch (state)
            {
                case State.Following:
                    Follow();
                    CatchUp();
                    break;
                case State.HoldingHands:
                    WalkAlong();
                    break;
                case State.Travelling:
                    Copy();
                    break;
            }
        }

        /// <summary>The player offers a hand. Returns false if it is not taken.</summary>
        public bool TakeHand()
        {
            if (!IsFree)
            {
                return false;
            }

            if (state == State.Waiting)
            {
                Join();
                Joined?.Invoke();
            }

            StopHelping();
            state = State.HoldingHands;
            Pose = BodyPose.Move;
            return true;
        }

        public void LetGoOfHand()
        {
            if (state == State.HoldingHands)
            {
                Rejoin();
            }
        }

        /// <summary>The player calls. Whoever is close enough to see it gets a sign instead.</summary>
        public void Hear()
        {
            hurryUntil = Time.time + 4f;
            look.Answer();
            bool isClose = Vector3.Distance(transform.position, player.transform.position) < followDistance.x * 2f;
            if (isClose && PointOfInterest.TryFindNearest(player.transform.position, out Vector3 place))
            {
                look.PointAt(place, 2.6f);
            }
        }

        private void Join()
        {
            CompanionBond.Remember();
            teamwork.Partner = this;
            state = State.Following;
            trail.Restart();
            next = 0;
        }

        private void WatchPlayer()
        {
            Vector3 position = player.transform.position;
            float jumped = Vector3.Distance(position, lastPlayerPosition);
            lastPlayerPosition = position;
            if (state == State.Waiting)
            {
                return;
            }

            hands.Help = 1f;
            if (jumped > Mathf.Max(MaxStepAway, player.Velocity.magnitude * Time.deltaTime * 4f))
            {
                FollowSomewhereElse(position);
            }

            next = Mathf.Max(0, next - trail.Record());
        }

        /// <summary>The player was moved in one go: put back after a fall, or taken away by a lift.</summary>
        private void FollowSomewhereElse(Vector3 position)
        {
            trail.CutBack(position);
            if (Vector3.Distance(transform.position, position) > lostDistance)
            {
                StopHelping();
                trail.Restart();
                PlaceBeside();
            }
            else if (state == State.Following || state == State.Travelling)
            {
                Rejoin();
            }
        }

        // ---- Following ----

        private void Follow()
        {
            float ahead = trail.DistanceToEnd(transform.position, next, runSpeed * 2f);
            isWalking = next < trail.End && WantsToWalk(ahead);
            if (!isWalking)
            {
                blockedFor = 0f;
                Halt();
                HelpAlong();
                return;
            }

            idleSince = Time.time;
            if (!trail[next].IsOnFoot)
            {
                StartCopying();
                return;
            }

            TakeShortcut();
            TrailStep step = trail[next];
            bool isLow = step.Kind == Travel.Sneak || player.IsCrouching;
            if (!IsWithinReach(step.Position) || (!step.IsSteady && !trail.HasSteadyGround(next)))
            {
                Wait();
                return;
            }

            blockedFor = 0f;
            float speed = isLow ? sneakSpeed : PickSpeed(ahead);
            Pose = isLow ? BodyPose.Crouch : BodyPose.Move;
            isGroundSteady = step.IsSteady;
            if (WalkTo(step.Position, isLow && ahead > followDistance.x * 2f ? walkSpeed : speed))
            {
                next++;
            }
        }

        /// <summary>Starts late and stops early, so that they do not shuffle along with every little move of the player.</summary>
        private bool WantsToWalk(float ahead)
        {
            if (!isGroundSteady)
            {
                return true;
            }

            bool isCalled = Time.time < hurryUntil;
            float stopAt = isCalled ? calledDistance : followDistance.y;
            float startAt = isCalled || isWalking ? stopAt : followDistance.x;
            return ahead > startAt && Vector3.Distance(transform.position, player.transform.position) > stopAt;
        }

        private float PickSpeed(float ahead)
        {
            if (ahead > followDistance.x * 2.4f || Time.time < hurryUntil)
            {
                return runSpeed;
            }

            return Mathf.Max(walkSpeed, player.Speed);
        }

        /// <summary>Cuts corners where the ground allows it, instead of walking in the player's footsteps.</summary>
        private void TakeShortcut()
        {
            if (Time.time < nextShortcut)
            {
                return;
            }

            nextShortcut = Time.time + ShortcutPause;
            isOpenAhead = Footing.IsOpen(transform.position, trail[next].Position);
            int last = next;
            while (last < trail.End - 1 && last < next + ShortcutSteps && trail[last + 1].IsOnFoot && trail[last + 1].IsSteady)
            {
                last++;
            }

            for (int i = last; i > next; i -= 3)
            {
                if (Footing.CanWalk(transform.position, trail[i].Position))
                {
                    next = i;
                    isOpenAhead = true;
                    return;
                }
            }
        }

        private bool IsWithinReach(Vector3 place)
        {
            Vector3 gap = place - transform.position;
            float height = Mathf.Abs(gap.y);
            gap.y = 0f;
            bool isNearby = gap.magnitude < MaxStepAway || Footing.CanWalk(transform.position, place);
            return isOpenAhead && height < MaxStepUp + gap.magnitude * 0.6f && isNearby;
        }

        private void Wait()
        {
            blockedFor += Time.deltaTime;
            Halt();
        }

        private void Halt()
        {
            velocity = Vector3.MoveTowards(velocity, Vector3.zero, acceleration * 1.5f * Time.deltaTime);
            KeepClear();
            StayOnFloor();
            if (player.IsCrouching || look.Fear > 0.35f)
            {
                idleSince = Time.time;
                Pose = BodyPose.Crouch;
            }
            else
            {
                bool isBored = Time.time > idleSince + timeToSitDown && blockedFor <= 0f && Speed < 0.1f;
                Pose = isBored ? BodyPose.Sit : BodyPose.Move;
            }
        }

        /// <summary>Walks straight toward a place. Returns true once there.</summary>
        private bool WalkTo(Vector3 place, float speed)
        {
            Vector3 way = place - transform.position;
            way.y = 0f;
            float distance = way.magnitude;
            if (distance < ArrivalDistance)
            {
                return true;
            }

            velocity = Vector3.MoveTowards(velocity, way / distance * speed, acceleration * Time.deltaTime);
            velocity.y = 0f;
            transform.position += Vector3.ClampMagnitude(velocity * Time.deltaTime, distance);
            TurnTo(way);
            StayOnFloor();
            return false;
        }

        private void StayOnFloor()
        {
            if (Footing.TryFindFloor(transform.position, out RaycastHit floor))
            {
                Vector3 position = transform.position;
                position.y = Mathf.MoveTowards(position.y, floor.point.y, FootSnapSpeed * Time.deltaTime);
                transform.position = position;
                platform = floor.collider.GetComponentInParent<Platform>();
            }
            else
            {
                platform = null;
            }
        }

        private void RidePlatform()
        {
            if (platform != null && state != State.Travelling)
            {
                transform.position += platform.Step;
            }
        }

        /// <summary>Makes room when the player walks into them.</summary>
        private void KeepClear()
        {
            Vector3 away = transform.position - player.transform.position;
            float height = Mathf.Abs(away.y);
            away.y = 0f;
            if (away.magnitude > personalSpace || height > personalSpace)
            {
                return;
            }

            idleSince = Time.time;
            Vector3 aside = away.magnitude > 0.1f ? away.normalized : -player.transform.forward;
            if (player.Speed > 1f)
            {
                Vector3 across = Vector3.Cross(Vector3.up, player.Velocity).normalized;
                aside = (aside + across * (Vector3.Dot(across, aside) < 0f ? -1f : 1f)).normalized;
            }

            foreach (float angle in SidestepAngles)
            {
                Vector3 way = Quaternion.AngleAxis(angle, Vector3.up) * aside;
                if (Footing.CanWalk(transform.position, transform.position + way * SidestepSpace))
                {
                    transform.position += way * (walkSpeed * 0.7f * Time.deltaTime);
                    velocity = way * (walkSpeed * 0.4f);
                    return;
                }
            }
        }

        public void TurnTo(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direction), 1f - Mathf.Exp(-SmoothTurn * Time.deltaTime));
            }
        }

        // ---- Copying jumps, climbs and swings ----

        private void StartCopying()
        {
            TrailStep first = trail[next];
            Vector3 gap = transform.position - first.Position;
            bool isRopeTaken = first.Rope != null && first.Rope.IsHeld;
            if (first.NeedsHand || gap.magnitude > MaxTravelGap || isRopeTaken)
            {
                Wait();
                return;
            }

            state = State.Travelling;
            platform = null;
            travelClock = travelStart = first.Time;
            travelOffset = gap;
            blockedFor = 0f;
        }

        private void Copy()
        {
            Travel kind = trail[next].Kind;
            travelClock += Time.deltaTime * (kind == Travel.Climb || kind == Travel.Hang ? ClimbRate : 1f);
            while (next < trail.End - 1 && !trail[next].IsOnFoot && trail[next + 1].Time <= travelClock)
            {
                next++;
            }

            TrailStep from = trail[next];
            if (from.IsOnFoot || next >= trail.End - 1)
            {
                Land();
                return;
            }

            TrailStep to = trail[next + 1];
            float along = Mathf.InverseLerp(from.Time, to.Time, travelClock);
            float blend = 1f - Mathf.Clamp01((travelClock - travelStart) / TravelBlendTime);
            Vector3 position = Vector3.Lerp(from.Position, to.Position, along) + travelOffset * (blend * blend);
            velocity = Vector3.Lerp(velocity, (position - transform.position) / Time.deltaTime, 0.35f);
            transform.position = position;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, from.Facing, 0f), 1f - Mathf.Exp(-SmoothTurn * Time.deltaTime));
            Pose = PoseFor(from.Kind);
            HoldRope(from.Kind == Travel.Swing ? from.Rope : null);
        }

        private static BodyPose PoseFor(Travel kind)
        {
            switch (kind)
            {
                case Travel.Climb:
                    return BodyPose.Climb;
                case Travel.Hang:
                    return BodyPose.Hang;
                case Travel.Swing:
                    return BodyPose.Swing;
                default:
                    return BodyPose.Air;
            }
        }

        /// <summary>The rope follows the hands, the same way it does for the player.</summary>
        private void HoldRope(SwingRope wanted)
        {
            if (rope != null && rope != wanted)
            {
                rope.LetGo();
            }

            rope = wanted;
            if (rope != null && teamwork.Rope != rope)
            {
                Vector3 hand = transform.position + transform.forward * rope.Thickness + Vector3.up * look.RopeHandHeight;
                rope.Hold(hand, Vector3.Distance(rope.Top, hand));
            }
        }

        private void Land()
        {
            HoldRope(null);
            DustPuffs.Kick(transform.position, LandingDust);
            velocity.y = 0f;
            state = State.Following;
            Pose = BodyPose.Move;
        }

        // ---- Falling behind ----

        /// <summary>Someone out of sight can take the vents. They come back into view from the edge of the picture.</summary>
        private void CatchUp()
        {
            float distance = Vector3.Distance(transform.position, player.transform.position);
            if (distance < lostDistance && blockedFor < patience)
            {
                return;
            }

            if (IsOnScreen(transform.position))
            {
                if (blockedFor > patience * 2f)
                {
                    LeapCloser();
                }

                return;
            }

            for (int i = trail.End - 1; i > next; i--)
            {
                TrailStep step = trail[i];
                if (step.IsOnFoot && step.IsSteady && !IsOnScreen(step.Position))
                {
                    if (Vector3.Distance(step.Position, player.transform.position) < distance)
                    {
                        transform.position = step.Position;
                        velocity = Vector3.zero;
                        platform = null;
                        next = i;
                    }

                    break;
                }
            }

            blockedFor = 0f;
        }

        /// <summary>Stuck in plain sight, for example because a platform left. One brave jump leads back to the player.</summary>
        private void LeapCloser()
        {
            blockedFor = 0f;
            for (int i = trail.End - 1; i > next; i--)
            {
                TrailStep step = trail[i];
                Vector3 way = step.Position - transform.position;
                bool isInRange = way.y < leapRange.y && way.y > -leapRange.y * 2f && new Vector2(way.x, way.z).magnitude < leapRange.x;
                Vector3 up = Vector3.up * LeapHeight;
                if (step.IsOnFoot && step.IsSteady && isInRange && Footing.IsOpen(transform.position + up, step.Position + up))
                {
                    StartHelping(LeapTo(step.Position, LeapHeight));
                    return;
                }
            }
        }

        private bool IsOnScreen(Vector3 feet)
        {
            Vector3 place = view.WorldToViewportPoint(feet + Vector3.up * BodyMiddle);
            return place.z > 0f && place.x > -ScreenMargin && place.x < 1f + ScreenMargin && place.y > -ScreenMargin * 2f && place.y < 1f + ScreenMargin * 2f;
        }

        private void PlaceBeside()
        {
            Vector3 center = Footing.FindLanding(player.transform.position);
            Vector3 best = center;
            foreach (Vector3 way in new[] { -player.transform.forward, player.transform.right, -player.transform.right, player.transform.forward })
            {
                Vector3 place = center + way * followDistance.y;
                if (Footing.CanWalk(center, place) && Footing.TryFindFloor(place, out RaycastHit floor))
                {
                    best = floor.point;
                    break;
                }
            }

            transform.SetPositionAndRotation(best, player.transform.rotation);
            velocity = Vector3.zero;
            platform = null;
            state = State.Following;
            next = Mathf.Max(0, trail.End - 1);
        }

        /// <summary>Goes back to following, from the nearest place on the trail that can be reached.</summary>
        private void Rejoin()
        {
            HoldRope(null);
            state = State.Following;
            Pose = BodyPose.Move;
            isGroundSteady = true;
            isOpenAhead = true;
            for (int i = trail.End - 1; i >= 0; i--)
            {
                if (trail[i].IsOnFoot && Footing.CanWalk(transform.position, trail[i].Position))
                {
                    next = i;
                    return;
                }
            }

            float nearest = float.MaxValue;
            for (int i = trail.End - 1; i >= 0; i--)
            {
                float distance = Vector3.Distance(transform.position, trail[i].Position);
                if (trail[i].IsOnFoot && distance < nearest)
                {
                    nearest = distance;
                    next = i;
                }
            }
        }

        // ---- Holding hands ----

        private void WalkAlong()
        {
            float side = teamwork.HandSide;
            Transform leader = player.transform;
            Vector3 beside = leader.position + leader.right * (side * handOffset.x) - leader.forward * handOffset.y;
            Vector3 behind = leader.position - leader.forward * (handOffset.y * 1.6f);
            Vector3 goal = Footing.CanWalk(leader.position, beside) ? beside : behind;

            Vector3 gap = goal - transform.position;
            Vector3 before = transform.position;
            float speed = player.Speed + gap.magnitude * 5f;
            transform.position = Vector3.MoveTowards(transform.position, goal, speed * Time.deltaTime);
            StayOnFloor();
            velocity = Vector3.Lerp(velocity, (transform.position - before) / Time.deltaTime, 0.3f);
            velocity.y = 0f;
            TurnTo(player.Speed > 0.5f ? leader.forward : leader.forward + leader.right * (-side * 0.5f));
            Pose = player.IsCrouching || player.IsSliding ? BodyPose.Crouch : BodyPose.Move;

            Vector3 middle = (teamwork.HandShoulder + look.Shoulder(side < 0f)) * 0.5f;
            middle.y = Mathf.Min(leader.position.y, transform.position.y) + handHeight;
            teamwork.HoldAt(middle);
            look.HoldAt(side < 0f, middle);
        }

        // ---- Helping ----

        private void LookForWork()
        {
            HelpSpot spot = HelpSpot.FindWanted(this);
            if (spot != null)
            {
                StartHelping(spot.Help(this));
            }
        }

        /// <summary>Leaves everything else and does this first.</summary>
        public void StartHelping(IEnumerator task)
        {
            StopHelping();
            state = State.Helping;
            StartCoroutine(Work(task));
        }

        private IEnumerator Work(IEnumerator task)
        {
            yield return task;
            Rejoin();
        }

        private void StopHelping()
        {
            StopAllCoroutines();
            HoldRope(null);
        }

        /// <summary>Pulls at vines that hold the player, and puts a shoulder to heavy things.</summary>
        private void HelpAlong()
        {
            if (snare.IsCaught)
            {
                TurnTo(player.transform.position - transform.position);
                Pose = BodyPose.Pull;
                look.ReachFor(player.transform.position + Vector3.up * handHeight);
                if (Time.time > nextVinePull)
                {
                    nextVinePull = Time.time + vinePullTime;
                    snare.PullFree(transform.position - player.transform.position);
                }
            }
            else if (hands.IsDragging)
            {
                PushAlong();
            }
        }

        private void PushAlong()
        {
            Transform leader = player.transform;
            foreach (float side in new[] { 1f, -1f })
            {
                Vector3 place = leader.position + leader.right * (side * personalSpace * 1.05f);
                if (!Footing.CanWalk(leader.position, place))
                {
                    continue;
                }

                hands.Help = pushHelp;
                transform.position = Vector3.MoveTowards(transform.position, new Vector3(place.x, transform.position.y, place.z), runSpeed * Time.deltaTime);
                velocity = player.Velocity;
                TurnTo(leader.forward);
                Pose = Vector3.Dot(player.Velocity, leader.forward) < -0.1f ? BodyPose.Pull : BodyPose.Push;
                return;
            }
        }

        // ---- Moves for help spots ----

        /// <summary>Walks to a place. Jumps there if there is no way on foot.</summary>
        public IEnumerator GoTo(Vector3 place, float speed)
        {
            Pose = BodyPose.Move;
            float nextCheck = 0f;
            float giveUpAt = Time.time + 6f;
            while (true)
            {
                Vector3 gap = place - transform.position;
                gap.y = 0f;
                if (gap.magnitude < ArrivalDistance)
                {
                    break;
                }

                if (Time.time > nextCheck)
                {
                    nextCheck = Time.time + ShortcutPause * 2f;
                    Vector3 ahead = transform.position + Vector3.ClampMagnitude(place - transform.position, LookAhead);
                    if (Time.time > giveUpAt || !Footing.CanWalk(transform.position, ahead))
                    {
                        yield return LeapTo(place, LeapHeight);
                        break;
                    }
                }

                WalkTo(place, speed);
                yield return null;
            }

            velocity = Vector3.zero;
        }

        /// <summary>Jumps to a place in an arc that rises this far above the higher end.</summary>
        public IEnumerator LeapTo(Vector3 place, float height)
        {
            Vector3 start = transform.position;
            float top = Mathf.Max(start.y, place.y) + height;
            float rise = Mathf.Sqrt(2f * (top - start.y) / JumpGravity);
            float fall = Mathf.Sqrt(2f * (top - place.y) / JumpGravity);
            float upSpeed = JumpGravity * rise;
            platform = null;
            Pose = BodyPose.Air;
            look.Strain();
            for (float time = 0f; time < rise + fall; time += Time.deltaTime)
            {
                Vector3 position = Vector3.Lerp(start, place, time / (rise + fall));
                position.y = start.y + upSpeed * time - 0.5f * JumpGravity * time * time;
                velocity = (position - transform.position) / Time.deltaTime;
                transform.position = position;
                TurnTo(place - start);
                yield return null;
            }

            transform.position = place;
            velocity = Vector3.zero;
            Pose = BodyPose.Move;
            DustPuffs.Kick(place, LandingDust);
        }

        /// <summary>Runs up a wall, further than they could jump. Only ends well if somebody holds on to them up there.</summary>
        public IEnumerator ScrambleTo(Vector3 place, Vector3 wall)
        {
            Vector3 start = transform.position;
            Pose = BodyPose.Climb;
            platform = null;
            for (float time = 0f; time < ScrambleTime; time += Time.deltaTime)
            {
                float rise = 1f - Mathf.Pow(1f - time / ScrambleTime, 2f);
                transform.position = Vector3.Lerp(start, place, rise);
                velocity = Vector3.up * walkSpeed;
                TurnTo(wall);
                yield return null;
            }

            transform.position = place;
        }

        /// <summary>Moves through a place where nobody could walk upright, such as a vent.</summary>
        public IEnumerator CrawlTo(Vector3 place, float speed)
        {
            Pose = BodyPose.Crouch;
            platform = null;
            while ((place - transform.position).sqrMagnitude > 0.02f)
            {
                Vector3 before = transform.position;
                transform.position = Vector3.MoveTowards(before, place, speed * Time.deltaTime);
                velocity = (transform.position - before) / Time.deltaTime;
                TurnTo(place - before);
                yield return null;
            }

            velocity = Vector3.zero;
        }

        /// <summary>Stands still and turns toward something for this frame.</summary>
        public void StandFacing(Vector3 direction, BodyPose pose)
        {
            velocity = Vector3.zero;
            Pose = pose;
            TurnTo(direction);
        }
    }
}
