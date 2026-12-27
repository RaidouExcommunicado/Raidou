using System.Collections.Generic;
using Raidou.Core;
using Raidou.Interaction;
using Raidou.Player;
using Raidou.Scares;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>
    /// The thing that lives in deep water. It is blind and feels what falls in or hangs low above it. Then it swims below,
    /// the water swells, and it snatches upward. Every miss makes it reach higher.
    /// Something thrown in keeps it chewing, but each time for less long. When it is fed up, it spits that back and
    /// goes for the player on dry land.
    /// Place it at the height of the surface, in the middle of the open water it circles in.
    /// </summary>
    [RequireComponent(typeof(JumpscareFace))]
    public class DrownedAI : MonoBehaviour, IHunter
    {
        private const float ActiveDistance = 150f;
        private const float HiddenHeight = -7f;
        private const float DiveHeight = -5f;
        private const float LookAhead = 7f;
        private const float BiteDistance = 4f;
        private const float ArrivalDistance = 1.5f;
        private const float OpenWaterRadius = 2.6f;
        private const float SearchStep = 1.5f;
        private const int SearchDirections = 20;
        private const float FloorMargin = 3f;
        private const float MouthAboveHead = 2.5f;
        private const float WarningHeight = 5f;
        private const float WakeTime = 1f;
        private const float SnapTime = 0.5f;
        private const float SinkTime = 0.9f;
        private const float SpitHeight = 8f;
        private const float SpitWindup = 0.45f;
        private const float SpitTime = 0.95f;
        private const float SpitFlightTime = 1.1f;
        private const float ChewsPerSecond = 2.2f;
        private const float LeftoverTime = 6f;

        private enum State
        {
            Asleep,
            Waking,
            Circling,
            Seeking,
            Swelling,
            Snatching,
            Striking,
            Sinking,
            Fetching,
            Eating,
            Spitting,
        }

        [Header("Body")]
        [SerializeField] private CreatureRig rig;
        [SerializeField] private BendingTrunk trunk;
        [SerializeField] private Transform head;
        [Tooltip("Where it holds what it eats.")]
        [SerializeField] private Transform mouth;
        [Tooltip("Loops while it is awake.")]
        [SerializeField] private AudioSource voice;

        [Header("Water")]
        [SerializeField] private DeepWater pool;
        [Tooltip("The patch of water that moves with it.")]
        [SerializeField] private WaterSwell water;
        [Tooltip("Layers it cannot come up through.")]
        [SerializeField] private LayerMask groundMask = (1 << 6) | (1 << 7);

        [Header("Swimming")]
        [SerializeField] private Vector2 circleSize = new Vector2(7f, 13f);
        [SerializeField] private float circleSpeed = 9f;
        [SerializeField] private float huntSpeed = 21f;
        [SerializeField] private float turnSpeed = 240f;

        [Header("Snatching what hangs above the water")]
        [Tooltip("How long the player can be above the water before it comes, in seconds.")]
        [SerializeField] private float noticeTime = 1.4f;
        [Tooltip("How long the water swells before it comes up. Gets shorter with every miss.")]
        [SerializeField] private Vector2 swellTime = new Vector2(1.6f, 1.1f);
        [Tooltip("It no longer follows the player this long before it comes up.")]
        [SerializeField] private float lockTime = 0.6f;
        [SerializeField] private float followSpeed = 5f;
        [Tooltip("How far above the surface it reaches at first, and at most.")]
        [SerializeField] private Vector2 reachHeight = new Vector2(12.5f, 20f);
        [Tooltip("How many misses until it reaches as high as it can.")]
        [SerializeField] private int missesToFullReach = 3;
        [SerializeField] private float riseTime = 0.3f;
        [SerializeField] private float grabRadius = 4f;
        [SerializeField] private float restTime = 1.8f;

        [Header("Eating what is thrown in")]
        [Tooltip("How long it chews on the first thing, the second, and so on. After the last one it is fed up.")]
        [SerializeField] private float[] chewTimes = { 8f, 5.5f, 3.5f };
        [Tooltip("How long until it forgets one meal, in seconds.")]
        [SerializeField] private float digestTime = 45f;
        [Tooltip("Where it spits the leftovers, on dry land.")]
        [SerializeField] private Transform spitSpot;

        [Header("Fed up: striking onto dry land")]
        [SerializeField] private float rageTime = 18f;
        [SerializeField] private float strikeRange = 15f;
        [SerializeField] private float strikeRadius = 3.8f;
        [Tooltip("How long it stands over the edge before it comes down, in seconds.")]
        [SerializeField] private float strikeWarning = 0.7f;

        [Header("Falling in")]
        [Tooltip("It gets to whoever falls in within this distance. While it eats, only right next to it.")]
        [SerializeField] private Vector2 takeDistance = new Vector2(45f, 9f);

        [Header("Sounds")]
        [SerializeField] private AudioClip swellSound;
        [SerializeField] private AudioClip riseSound;
        [SerializeField] private AudioClip snapSound;
        [SerializeField] private AudioClip splashSound;
        [SerializeField] private AudioClip chewSound;
        [SerializeField] private AudioClip spitSound;

        private readonly List<Carryable> floating = new List<Carryable>();

        private PlayerController player;
        private PlayerFalling playerFalling;
        private Bounds poolArea;
        private float surface;
        private Vector3 lair;
        private State state = State.Asleep;
        private float stateTime;
        private Vector3 spot;
        private Vector3 strikePoint;
        private float headHeight = HiddenHeight;
        private float circleAngle;
        private float noticed;
        private float rest;
        private float rage;
        private float digested;
        private int misses;
        private int meals;
        private int chews;
        private bool isStriking;
        private bool hasActed;
        private bool isRefusing;
        private bool isWarning;
        private Carryable meal;
        private Carryable leftovers;
        private float spatAt = float.NegativeInfinity;

        public bool IsHunting => state == State.Seeking || state == State.Swelling || state == State.Snatching || state == State.Striking;
        public Vector3 Position => new Vector3(transform.position.x, surface, transform.position.z);

        private bool IsAwake => state != State.Asleep && state != State.Waking;
        private bool IsBusy => state == State.Fetching || state == State.Eating || state == State.Spitting;
        private bool IsFedUp => meals >= chewTimes.Length;
        private float Annoyance => Mathf.Clamp01((float)misses / missesToFullReach);
        private float SwellDuration => Mathf.Lerp(swellTime.x, swellTime.y, Annoyance);

        private void Awake()
        {
            GameObject found = GameObject.FindGameObjectWithTag(GameTags.Player);
            player = found.GetComponent<PlayerController>();
            playerFalling = found.GetComponent<PlayerFalling>();
            surface = transform.position.y;
            lair = transform.position;
            poolArea = pool.GetComponent<Collider>().bounds;
            Sound.SetUpDistance(voice);

            // The water stays where it is when the creature jumps out of it.
            water.transform.SetParent(transform.parent, true);
            water.transform.rotation = Quaternion.identity;
            Place(HiddenHeight);
        }

        private void OnEnable()
        {
            Threat.Add(this);
            pool.ObjectFellIn += OnObjectFellIn;
            pool.TryTakePlayer = TryTakePlayer;
        }

        private void OnDisable()
        {
            Threat.Remove(this);
            pool.ObjectFellIn -= OnObjectFellIn;
            pool.TryTakePlayer = null;
            trunk.Straighten();
            voice.Stop();
            water.Swell = 0f;
            water.Ripple = 0f;
        }

        private void Update()
        {
            bool isAlone = FlatDistance(player.transform.position, lair) > ActiveDistance;
            if (isAlone && state == State.Circling)
            {
                water.Ripple = 0f;
                return;
            }

            stateTime += Time.deltaTime;
            rage -= Time.deltaTime;
            rest -= Time.deltaTime;
            Digest();
            if (leftovers != null && leftovers.IsCarried && leftovers != meal && !floating.Contains(leftovers))
            {
                leftovers = null; // The player took it again, so it is a new meal.
            }

            switch (state)
            {
                case State.Waking: Wait(); break;
                case State.Circling: Circle(); break;
                case State.Seeking: Seek(); break;
                case State.Swelling: Swell(); break;
                case State.Snatching: Snatch(); break;
                case State.Striking: Strike(); break;
                case State.Sinking: Sink(); break;
                case State.Fetching: Fetch(); break;
                case State.Eating: Eat(); break;
                case State.Spitting: Spit(); break;
            }

            if (state != State.Asleep)
            {
                Place(headHeight);
                water.MoveTo(transform.position);
            }
        }

        /// <summary>
        /// Wakes it up. It comes up under the bait first, which shows the player what is in the water.
        /// That first time it stays below whoever already hangs there.
        /// </summary>
        public void WakeUnder(Transform bait)
        {
            if (state != State.Asleep)
            {
                return;
            }

            voice.Play();
            spot = bait.position;
            transform.position = new Vector3(spot.x, transform.position.y, spot.z);
            Change(State.Waking);
        }

        private void Change(State next)
        {
            state = next;
            stateTime = 0f;
            hasActed = false;
            if (next != State.Swelling)
            {
                water.Swell = 0f;
            }

            rig.Reach = next == State.Eating ? 1f : 0f;
            rig.Raise = next == State.Snatching || next == State.Striking ? 1f : 0f;
            rig.JawOpen = next == State.Snatching || next == State.Striking ? 1f : 0.15f;
            rig.LookTarget = null;
        }

        private void Digest()
        {
            digested += meals > 0 && !IsBusy ? Time.deltaTime : 0f;
            if (digested > digestTime)
            {
                digested = 0f;
                meals--;
            }
        }

        // ---- Moods

        private void Wait()
        {
            headHeight = HiddenHeight;
            water.Ripple = 0.6f;
            if (stateTime > WakeTime)
            {
                isWarning = true;
                BeginSwelling(false);
            }
        }

        private void Circle()
        {
            circleAngle += circleSpeed / circleSize.y * Time.deltaTime;
            Vector3 target = lair + new Vector3(Mathf.Cos(circleAngle) * circleSize.x, 0f, Mathf.Sin(circleAngle) * circleSize.y);
            Swim(target, circleSpeed * 1.3f, 0.8f);

            if (TryBeginFetching())
            {
                return;
            }

            bool isTempting = IsPlayerAboveWater() && player.transform.position.y - surface < reachHeight.y + 4f;
            noticed = Mathf.Max(0f, noticed + (isTempting ? Time.deltaTime : -Time.deltaTime));
            if (rest > 0f)
            {
                return;
            }

            if (noticed > noticeTime * Mathf.Lerp(1f, 0.4f, Annoyance))
            {
                isStriking = false;
                Change(State.Seeking);
            }
            else if (rage > 0f && !isTempting && player.IsGrounded && TryFindOpenWater(player.transform.position, strikeRange, out spot))
            {
                isStriking = true;
                Change(State.Seeking);
            }
        }

        private void Seek()
        {
            if (TryBeginFetching())
            {
                return;
            }

            bool isLost = isStriking ? !player.IsGrounded || rage <= 0f : !IsPlayerAboveWater();
            float range = isStriking ? strikeRange : poolArea.size.x;
            if (isLost || !TryFindOpenWater(player.transform.position, range, out spot))
            {
                rest = restTime * 0.3f;
                Change(State.Circling);
                return;
            }

            Swim(spot, huntSpeed, -0.4f);
            if (FlatDistance(transform.position, spot) < ArrivalDistance)
            {
                BeginSwelling(isStriking);
            }
        }

        private void BeginSwelling(bool strikes)
        {
            isStriking = strikes;
            Sound.Play(swellSound, Position);
            Change(State.Swelling);
        }

        private void Swell()
        {
            headHeight = Mathf.MoveTowards(headHeight, HiddenHeight, 14f * Time.deltaTime);
            trunk.Curl = 0f;
            water.Swell = Mathf.Clamp01(stateTime / SwellDuration * 1.3f);
            water.Ripple = 1f;

            bool isLocked = stateTime > SwellDuration - lockTime;
            if (!isLocked && (isStriking || IsPlayerAboveWater()) && TryFindOpenWater(player.transform.position, strikeRange, out Vector3 newSpot))
            {
                spot = newSpot;
            }

            Vector3 step = Vector3.MoveTowards(transform.position, new Vector3(spot.x, transform.position.y, spot.z), followSpeed * Time.deltaTime);
            transform.position = step;
            TurnTo(isStriking ? player.transform.position - Position : Vector3.back);

            if (stateTime > SwellDuration)
            {
                strikePoint = player.transform.position;
                water.Splash(1f);
                Sound.Play(riseSound, Position);
                CameraShake.Shake(0.45f);
                Change(isStriking ? State.Striking : State.Snatching);
            }
        }

        /// <summary>Straight up, jaws first.</summary>
        private void Snatch()
        {
            float top = Mathf.Lerp(reachHeight.x, reachHeight.y, Annoyance) - MouthAboveHead;
            if (isWarning && IsPlayerAboveWater())
            {
                top = WarningHeight;
            }

            float risen = Mathf.Clamp01(stateTime / riseTime);
            headHeight = Mathf.Lerp(HiddenHeight, top, 1f - (1f - risen) * (1f - risen));
            trunk.Curl = 0f;
            water.Ripple = 1f;
            rig.LookTarget = head.position + Vector3.up * 10f + Vector3.back * 4f;

            float feet = player.transform.position.y - surface;
            bool isWithinReach = feet < headHeight + MouthAboveHead && FlatDistance(player.transform.position, Position) < grabRadius;
            if (isWithinReach && !isWarning && IsPlayerAboveWater())
            {
                Catch();
                return;
            }

            if (!hasActed && risen >= 1f)
            {
                hasActed = true;
                rig.JawOpen = 0f;
                Sound.Play(snapSound, head.position);
            }

            if (stateTime > riseTime + SnapTime)
            {
                misses = isWarning ? 0 : Mathf.Min(misses + 1, missesToFullReach);
                isWarning = false;
                Change(State.Sinking);
            }
        }

        /// <summary>Up beside the player, then down on top of them.</summary>
        private void Strike()
        {
            float distance = FlatDistance(strikePoint, Position);
            if (stateTime < strikeWarning)
            {
                headHeight = Mathf.Lerp(HiddenHeight, 15f, Mathf.SmoothStep(0f, 1f, stateTime / (strikeWarning * 0.8f)));
                trunk.Curl = 0f;
                rig.LookTarget = strikePoint;
                TurnTo(strikePoint - Position);
                return;
            }

            trunk.Curl = Mathf.Lerp(30f, 95f, Mathf.InverseLerp(4f, strikeRange, distance));
            float fallen = Mathf.Clamp01((stateTime - strikeWarning) / 0.2f);
            headHeight = Mathf.Lerp(15f, strikePoint.y - surface + 3f, fallen * fallen);
            rig.Raise = 0f;
            rig.Reach = 1f;

            if (!hasActed && fallen >= 1f)
            {
                hasActed = true;
                rig.JawOpen = 0f;
                Sound.Play(snapSound, strikePoint);
                CameraShake.Shake(0.7f);
                DustPuffs.Kick(strikePoint, 1.6f);
                if (FlatDistance(player.transform.position, strikePoint) < strikeRadius && Mathf.Abs(player.transform.position.y - strikePoint.y) < 5f)
                {
                    Catch();
                    return;
                }
            }

            if (stateTime > strikeWarning + 0.9f)
            {
                Change(State.Sinking);
            }
        }

        private void Sink()
        {
            float sunk = Mathf.Clamp01(stateTime / SinkTime);
            headHeight = Mathf.MoveTowards(headHeight, HiddenHeight, Mathf.Lerp(4f, 46f, sunk) * Time.deltaTime);
            trunk.Curl = 0f;
            water.Ripple = 1f;

            if (!hasActed && headHeight < 1f)
            {
                hasActed = true;
                water.Splash(0.8f);
                Sound.Play(splashSound, Position, 0.8f, 0.8f);
            }

            if (sunk >= 1f && headHeight <= HiddenHeight)
            {
                rest = restTime;
                noticed = 0f;
                Change(State.Circling);
            }
        }

        // ---- Being fed

        private void OnObjectFellIn(Carryable thing)
        {
            // It floats until the creature comes for it.
            Vector3 place = thing.transform.position;
            thing.PickUp(pool.transform, pool.transform.InverseTransformPoint(new Vector3(place.x, surface, place.z)));
            floating.Add(thing);

            if (state == State.Asleep)
            {
                voice.Play();
                Change(State.Circling);
            }
        }

        private bool TryBeginFetching()
        {
            if (floating.Count == 0 || rage > 0f)
            {
                return false;
            }

            meal = floating[0];
            floating.RemoveAt(0);
            Change(State.Fetching);
            return true;
        }

        private void Fetch()
        {
            Swim(meal.transform.position, huntSpeed, 0f);
            rig.JawOpen = 0.8f;
            bool isInReach = FlatDistance(head.position, meal.transform.position) < BiteDistance
                || FlatDistance(transform.position, meal.transform.position) < ArrivalDistance;
            if (!isInReach)
            {
                return;
            }

            // What it just spat out and rolled back in does not count as another meal.
            bool isLeftover = meal == leftovers && Time.time < spatAt + LeftoverTime;
            isRefusing = IsFedUp && !isLeftover;
            meal.PickUp(mouth, Vector3.zero);
            water.Splash(0.5f);
            Sound.Play(snapSound, Position);
            leftovers = null;
            chews = 0;
            if (!TryFindOpenWater(transform.position, strikeRange, out spot))
            {
                spot = lair;
            }

            Change(isLeftover || IsFedUp ? State.Spitting : State.Eating);
        }

        private void Eat()
        {
            headHeight = Mathf.MoveTowards(headHeight, 5f, 9f * Time.deltaTime);
            DriftToSpot();
            trunk.Curl = 12f;
            water.Ripple = 0.8f;
            TurnTo(new Vector3(-0.35f, 0f, -1f));

            float bite = stateTime * ChewsPerSecond;
            rig.JawOpen = Mathf.Repeat(bite, 1f) < 0.5f ? 0.75f : 0.25f;
            if (bite > chews)
            {
                chews++;
                Sound.Play(chewSound, head.position, 0.9f, Random.Range(0.85f, 1.15f));
            }

            if (stateTime > chewTimes[meals])
            {
                meals++;
                digested = 0f;
                isRefusing = false;
                Change(State.Spitting);
            }
        }

        private void Spit()
        {
            Vector3 target = isRefusing && player.IsGrounded ? player.transform.position : spitSpot.position;
            headHeight = Mathf.MoveTowards(headHeight, SpitHeight, 14f * Time.deltaTime);
            water.Ripple = 1f;
            TurnTo(target - Position);
            DriftToSpot();
            if (!hasActed && (headHeight < SpitHeight || FlatDistance(transform.position, spot) > ArrivalDistance))
            {
                // Not before it is up in the open.
                stateTime = 0f;
                trunk.Curl = 0f;
                return;
            }

            trunk.Curl = stateTime < SpitWindup ? -15f : 25f;
            rig.JawOpen = stateTime < SpitWindup ? 0f : 1f;

            if (!hasActed && stateTime > SpitWindup)
            {
                hasActed = true;
                Vector3 way = target + Vector3.up - mouth.position;
                meal.Release(way / SpitFlightTime - Physics.gravity * (SpitFlightTime * 0.5f), false);
                leftovers = meal;
                spatAt = Time.time;
                meal = null;
                Sound.Play(spitSound, head.position);
                if (isRefusing)
                {
                    rage = rageTime;
                    Sound.Play(riseSound, head.position);
                }
            }

            if (stateTime > SpitTime)
            {
                Change(State.Sinking);
            }
        }

        // ---- Catching

        private bool TryTakePlayer()
        {
            float distance = FlatDistance(player.transform.position, Position);
            if (IsAwake && distance < (IsBusy ? takeDistance.y : takeDistance.x))
            {
                Catch();
                return true;
            }

            // Too far away this time, but now it knows.
            misses = Mathf.Min(misses + 1, missesToFullReach);
            if (state == State.Asleep)
            {
                voice.Play();
                Change(State.Circling);
            }

            return false;
        }

        private void Catch()
        {
            JumpscareCamera.CatchPlayer(GetComponent<JumpscareFace>());
        }

        // ---- Moving

        private void Swim(Vector3 target, float speed, float height)
        {
            Vector3 way = target - transform.position;
            way.y = 0f;
            TurnTo(way);

            // It has to turn first, so it swims in curves.
            float facing = Mathf.Clamp01(Vector3.Dot(transform.forward, way.normalized));
            float step = Mathf.Min(speed * Mathf.Lerp(0.25f, 1f, facing) * Time.deltaTime, way.magnitude);
            transform.position += way.normalized * step;

            // Its head is far ahead of the rest. It ducks under everything that stands above the water.
            Vector3 ahead = head.position + transform.forward * LookAhead;
            bool isUnderFloor = IsCovered(transform.position) || IsCovered(head.position) || IsCovered(ahead);
            headHeight = Mathf.MoveTowards(headHeight, isUnderFloor ? DiveHeight : height, 12f * Time.deltaTime);
            trunk.Curl = 88f;
            rig.LookTarget = head.position + transform.forward * 20f + Vector3.up * 2f;
            water.Ripple = Mathf.Clamp01(speed / huntSpeed) * 0.9f;
        }

        private void DriftToSpot()
        {
            Vector3 target = new Vector3(spot.x, transform.position.y, spot.z);
            transform.position = Vector3.MoveTowards(transform.position, target, followSpeed * 1.6f * Time.deltaTime);
        }

        private void TurnTo(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, turnSpeed * Time.deltaTime);
            }
        }

        /// <summary>Moves the whole body up or down until the head is at this height above the surface.</summary>
        private void Place(float height)
        {
            float headAboveRoot = head.position.y - transform.position.y;
            Vector3 position = transform.position;
            position.y = surface + height - headAboveRoot;
            transform.position = position;
        }

        private bool IsPlayerAboveWater()
        {
            Vector3 position = player.transform.position;
            bool isOverPool = position.x > poolArea.min.x && position.x < poolArea.max.x && position.z > poolArea.min.z && position.z < poolArea.max.z;
            return isOverPool && !playerFalling.IsBlackedOut && !HasFloorBelow(position + Vector3.up, 0.3f);
        }

        private bool HasFloorBelow(Vector3 from, float radius)
        {
            float distance = from.y - surface - FloorMargin;
            return distance > 0f && Physics.SphereCast(from, radius, Vector3.down, out _, distance, groundMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Finds the closest place to a point where nothing is above the water. Prefers the side the camera looks from.</summary>
        private bool TryFindOpenWater(Vector3 near, float furthest, out Vector3 found)
        {
            for (float distance = 0f; distance <= furthest; distance += SearchStep)
            {
                int directions = distance > 0f ? SearchDirections : 1;
                for (int i = 0; i < directions; i++)
                {
                    // Starts toward the camera and alternates left and right.
                    float side = (i + 1) / 2 * (i % 2 == 0 ? 1f : -1f);
                    Vector3 direction = Quaternion.Euler(0f, 180f + side * 360f / directions, 0f) * Vector3.forward;
                    Vector3 point = near + direction * distance;
                    if (IsOpenWater(point))
                    {
                        found = new Vector3(point.x, surface, point.z);
                        return true;
                    }
                }
            }

            found = default;
            return false;
        }

        private bool IsOpenWater(Vector3 point)
        {
            Bounds area = poolArea;
            bool isInside = point.x > area.min.x + OpenWaterRadius && point.x < area.max.x - OpenWaterRadius
                && point.z > area.min.z + OpenWaterRadius && point.z < area.max.z - OpenWaterRadius;
            return isInside && !IsCovered(point);
        }

        private bool IsCovered(Vector3 point)
        {
            return HasFloorBelow(new Vector3(point.x, surface + reachHeight.y, point.z), OpenWaterRadius);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            return new Vector2(a.x - b.x, a.z - b.z).magnitude;
        }
    }
}
