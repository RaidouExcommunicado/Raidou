using System.Collections.Generic;
using Raidou.Core;
using Raidou.Interaction;
using Raidou.Scares;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>
    /// The robot that was built to play with Gabe, and the fourth house rule: do as your brother does.
    /// It walks exactly where the player walked, a few seconds later. It cannot be outrun or waited out, but it can be used:
    /// it steps on every pressure plate the player stepped on, for just as long.
    /// A closed door shuts it out for a while. It hates that: every time it comes back sooner and follows closer.
    /// </summary>
    public class LittleBrotherAI : Creature
    {
        private const float RecordInterval = 0.02f;
        private const int MaxSteps = 1024;
        private const float JoinDistance = 3f;
        private const float JoinPatience = 5f;
        private const float TearTime = 1f;
        private const float FollowSpeed = 26f;
        private const float DelayChangeSpeed = 0.5f;
        private const float StandingChest = 2f;
        private const float LowChest = 1f;
        private const float PoundInterval = 0.45f;
        private const float LowSlump = 0.8f;
        private const float MinVentDistance = 22f;
        private const int TimesUntilFurious = 4;

        private enum State { Caged, Hidden, Rattling, Emerging, Joining, Following, Pounding, Leaving, Entering, Gone }

        private struct Step
        {
            public float Time;
            public Vector3 Position;
            public float Turn;
            public bool IsLow;
        }

        [Header("Following")]
        [Tooltip("How many seconds behind the player it walks.")]
        [SerializeField] private float delay = 3.5f;
        [Tooltip("How much closer it follows each time it was shut out.")]
        [SerializeField] private float delayLoss = 0.6f;
        [SerializeField] private float shortestDelay = 1.7f;
        [Tooltip("Speed on the way to the player's footsteps.")]
        [SerializeField] private float joinSpeed = 18f;
        [SerializeField] private float reach = 2.4f;

        [Header("Cage")]
        [Tooltip("On: it starts in a cage, where it copies the player from side to side until it is released. Off: it waits in a vent.")]
        [SerializeField] private bool startsCaged = true;
        [Tooltip("How far the cage reaches to either side.")]
        [SerializeField] private float cageHalfWidth = 18f;
        [Tooltip("How many seconds behind the player it copies them in the cage.")]
        [SerializeField] private float cageDelay = 0.8f;
        [Tooltip("How long it stands still after its cage opened.")]
        [SerializeField] private float releaseTime = 1.4f;

        [Header("Being shut out")]
        [Tooltip("Holes in the walls it crawls through. They look into the room.")]
        [SerializeField] private Transform[] vents;
        [SerializeField] private float crawlDepth = 7f;
        [SerializeField] private float crawlTime = 0.7f;
        [Tooltip("How long a vent rattles before it comes out.")]
        [SerializeField] private float rattleTime = 1.3f;
        [SerializeField] private float poundTime = 1.6f;
        [Tooltip("How long it stays away the first time.")]
        [SerializeField] private float restTime = 6f;
        [Tooltip("How much sooner it comes back each time.")]
        [SerializeField] private float restLoss = 1.8f;
        [SerializeField] private float shortestRest = 0.6f;

        [Header("Look and sound")]
        [SerializeField] private Renderer[] body;
        [SerializeField] private TemperGlow temper;
        [SerializeField] private AudioClip laugh;
        [SerializeField] private AudioClip pound;
        [SerializeField] private AudioClip rattle;

        private readonly List<Step> steps = new List<Step>(MaxSteps);

        private State state;
        private Transform vent;
        private Vector3 cagePosition;
        private float stateTime;
        private float currentDelay;
        private float nextPound;
        private int timesShutOut;
        private PlateDoor doorInTheWay;
        private float ignoreWallsUntil;

        public override bool IsHunting => state == State.Joining || state == State.Following || state == State.Emerging;
        /// <summary>How many seconds behind the player it is trying to be. Falls every time it is shut out.</summary>
        public float Delay => delay;
        public int TimesShutOut => timesShutOut;

        private void Start()
        {
            currentDelay = delay;
            cagePosition = transform.position;
            Agent.enabled = false;
            Record();
            Enter(startsCaged ? State.Caged : State.Hidden);
        }

        private void Update()
        {
            if (JumpscareCamera.IsPlayerCaught || Time.deltaTime <= 0f)
            {
                return;
            }

            stateTime += Time.deltaTime;
            Record();
            Act();

            if (IsHunting)
            {
                TryCatch(reach);
            }
        }

        /// <summary>Its cage opened.</summary>
        public void Release()
        {
            if (state == State.Caged)
            {
                Invoke(nameof(StartJoining), releaseTime);
                Sound.Play(laugh, transform.position);
                Enter(State.Gone);
            }
        }

        /// <summary>Comes out of a vent, for example when the player enters its room.</summary>
        public void ComeOut()
        {
            if (state == State.Hidden || state == State.Gone)
            {
                Enter(State.Rattling);
            }
        }

        /// <summary>Gives up for good, for example when the player left its part of the bunker.</summary>
        public void Leave()
        {
            CancelInvoke();
            Agent.enabled = false;
            Show(false);
            Enter(State.Gone);
        }

        private void Act()
        {
            switch (state)
            {
                case State.Caged:
                    CopyFromCage();
                    break;

                case State.Hidden:
                    if (vent != null && stateTime >= restTime)
                    {
                        Enter(State.Rattling);
                    }

                    break;

                case State.Rattling:
                    if (stateTime >= rattleTime)
                    {
                        Enter(State.Emerging);
                    }

                    break;

                case State.Emerging:
                    Crawl(stateTime / crawlTime);
                    if (stateTime >= crawlTime)
                    {
                        StartJoining();
                    }

                    break;

                case State.Joining:
                    Join();
                    break;

                case State.Following:
                    Follow();
                    break;

                case State.Pounding:
                    Pound();
                    break;

                case State.Leaving:
                    if (HasArrived() || stateTime > JoinPatience)
                    {
                        Agent.enabled = false;
                        Enter(State.Entering);
                    }

                    break;

                case State.Entering:
                    Crawl(1f - stateTime / crawlTime);
                    if (stateTime >= crawlTime)
                    {
                        Show(false);
                        Enter(State.Hidden);
                    }

                    break;
            }
        }

        /// <summary>Mirrors the player from side to side, so that they can see what it does before it gets out.</summary>
        private void CopyFromCage()
        {
            Step step = Recall(Time.time - cageDelay);
            float x = Mathf.Clamp(step.Position.x, cagePosition.x - cageHalfWidth, cagePosition.x + cageHalfWidth);
            Place(new Vector3(x, cagePosition.y, cagePosition.z), step);
        }

        private void StartJoining()
        {
            transform.position = new Vector3(transform.position.x, PlayerFloor(), transform.position.z);
            Agent.enabled = true;
            Enter(State.Joining);
        }

        /// <summary>Runs to where the player was a few seconds ago.</summary>
        private void Join()
        {
            Step step = Recall(Time.time - currentDelay);
            GoTo(step.Position, joinSpeed);
            if (FlatDistance(transform.position, step.Position) <= JoinDistance)
            {
                Agent.enabled = false;
                Enter(State.Following);
            }
            else if (stateTime > JoinPatience)
            {
                GetShutOut(null); // The player's footsteps are behind a closed door.
            }
        }

        private void Follow()
        {
            currentDelay = Mathf.MoveTowards(currentDelay, delay, DelayChangeSpeed * Time.deltaTime);
            Step step = Recall(Time.time - currentDelay);

            Vector3 chest = Vector3.up * (step.IsLow ? LowChest : StandingChest);
            if (Time.time > ignoreWallsUntil &&
                Physics.Linecast(transform.position + chest, step.Position + chest, out RaycastHit wall, WallMask, QueryTriggerInteraction.Ignore))
            {
                GetShutOut(wall.collider.GetComponentInParent<PlateDoor>());
                return;
            }

            // Closes the last steps when it has just joined. After that it is exactly on the player's track.
            Place(Vector3.MoveTowards(transform.position, step.Position, FollowSpeed * Time.deltaTime), step);
        }

        private void GetShutOut(PlateDoor door)
        {
            doorInTheWay = door;
            timesShutOut++;
            delay = Mathf.Max(shortestDelay, delay - delayLoss);
            restTime = timesShutOut > 1 ? Mathf.Max(shortestRest, restTime - restLoss) : restTime;
            temper.Anger = Mathf.Min(1f, (float)timesShutOut / TimesUntilFurious);
            Agent.enabled = false;
            Enter(State.Pounding);
        }

        private void Pound()
        {
            TurnTowards(PlayerPosition, 360f);
            Rig.Raise = Mathf.Repeat(stateTime, PoundInterval) < PoundInterval * 0.5f ? 1f : 0.2f;
            if (stateTime >= nextPound)
            {
                nextPound += PoundInterval;
                Sound.Play(pound, transform.position, 0.8f, Random.Range(0.9f, 1.1f));
                CameraShake.Shake(0.15f);
            }

            if (stateTime < poundTime)
            {
                return;
            }

            // The same trick once too often: it no longer looks for another way round.
            if (timesShutOut >= TimesUntilFurious && doorInTheWay != null && doorInTheWay.enabled)
            {
                TearOpen(doorInTheWay);
                return;
            }

            vent = FindVent(transform.position, 0f);
            Agent.enabled = true;
            GoTo(vent.position, joinSpeed);
            Enter(State.Leaving);
        }

        private void TearOpen(PlateDoor door)
        {
            door.BreakOpen();
            ignoreWallsUntil = Time.time + TearTime;
            Sound.Play(laugh, transform.position, 1f, 0.7f);
            CameraShake.Shake(0.8f);
            DustPuffs.Kick(door.transform.position, 0.8f);

            currentDelay += stateTime; // It goes on from where it stopped, and catches up on the way.
            Enter(State.Following);
        }

        /// <summary>Climbs into or out of the vent. 0 is deep inside and 1 is in front of it.</summary>
        private void Crawl(float progress)
        {
            float depth = crawlDepth * (1f - Mathf.SmoothStep(0f, 1f, progress));
            transform.SetPositionAndRotation(vent.position - vent.forward * depth, vent.rotation);
        }

        private Transform FindVent(Vector3 near, float minDistance)
        {
            Transform best = null;
            float bestDistance = float.MaxValue;
            foreach (Transform candidate in vents)
            {
                float distance = FlatDistance(candidate.position, near);
                bool isTooClose = distance < minDistance;
                float cost = isTooClose ? 1000f - distance : distance;
                if (cost < bestDistance)
                {
                    best = candidate;
                    bestDistance = cost;
                }
            }

            return best;
        }

        private void Record()
        {
            if (steps.Count > 0 && Time.time - steps[steps.Count - 1].Time < RecordInterval)
            {
                return;
            }

            if (steps.Count == MaxSteps)
            {
                steps.RemoveRange(0, MaxSteps / 2);
            }

            steps.Add(new Step
            {
                Time = Time.time,
                Position = PlayerPosition,
                Turn = Player.transform.eulerAngles.y,
                IsLow = Player.IsCrouching || Player.IsSliding,
            });
        }

        /// <summary>Where the player was at a time in the past.</summary>
        private Step Recall(float time)
        {
            int index = steps.Count - 1;
            while (index > 0 && steps[index].Time > time)
            {
                index--;
            }

            Step before = steps[index];
            if (index == steps.Count - 1)
            {
                return before;
            }

            Step after = steps[index + 1];
            float share = Mathf.InverseLerp(before.Time, after.Time, time);
            before.Position = Vector3.Lerp(before.Position, after.Position, share);
            before.Turn = Mathf.LerpAngle(before.Turn, after.Turn, share);
            return before;
        }

        private float PlayerFloor()
        {
            return TryFindGround(transform.position, out Vector3 ground) ? ground.y : transform.position.y;
        }

        private void Place(Vector3 position, Step step)
        {
            transform.SetPositionAndRotation(position, Quaternion.Euler(0f, step.Turn, 0f));
            Rig.Slump = step.IsLow ? LowSlump : 0f;
        }

        private void Show(bool isVisible)
        {
            foreach (Renderer part in body)
            {
                part.enabled = isVisible;
            }
        }

        private void Enter(State next)
        {
            state = next;
            stateTime = 0f;
            nextPound = 0f;

            SetVoice(next == State.Caged || IsHunting);
            Rig.Reach = next == State.Joining || next == State.Following ? 0.75f : 0f;
            Rig.Raise = 0f;
            Rig.JawOpen = IsHunting ? 0.5f : 0f;
            Rig.Slump = 0f;

            switch (next)
            {
                case State.Hidden:
                    Show(false);
                    break;
                case State.Rattling:
                    vent = FindVent(PlayerPosition, MinVentDistance);
                    Sound.Play(rattle, vent.position);
                    DustPuffs.Kick(vent.position, 0.5f, vent.forward * 6f);
                    break;
                case State.Emerging:
                    Show(true);
                    Crawl(0f);
                    Rig.ResetMotion();
                    Sound.Play(laugh, vent.position, 1f, 1f + 0.08f * timesShutOut);
                    break;
            }
        }
    }
}
