using Raidou.Core;
using Raidou.Interaction;
using Raidou.Player;
using Raidou.Scares;
using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>
    /// The robot that puts out the lamps, and the second house rule: lights out at nine.
    /// Drinks light. The player's flashlight draws it from anywhere in the room, faster the longer it shines, and a lit lamp keeps it busy.
    /// When the light goes out it goes to where the player was heading, so the way to lose it is to switch off and turn aside.
    /// </summary>
    public class LamplighterAI : Creature
    {
        private const float ArrivalDistance = 3f;

        private enum State { Lurk, HuntLight, GoToLamp, Feed, Sniff }

        [Header("Senses")]
        [SerializeField] private float senseRange = 150f;
        [Tooltip("While it is feeding, only a flashlight this close draws it away.")]
        [SerializeField] private float distractRange = 22f;
        [Tooltip("How many seconds ahead it guesses when the light goes out.")]
        [SerializeField] private float guessTime = 0.9f;

        [Header("Movement")]
        [Tooltip("Where it waits until it has eaten. After that it stays around its last meal.")]
        [SerializeField] private Transform lair;
        [SerializeField] private float calmSpeed = 7f;
        [SerializeField] private float frenzySpeed = 21f;
        [Tooltip("Seconds of light until it reaches full speed.")]
        [SerializeField] private float frenzyTime = 5f;
        [SerializeField] private float reach = 4f;
        [SerializeField] private float feedTime = 10f;
        [SerializeField] private float sniffTime = 2.5f;

        [Header("Sound")]
        [SerializeField] private AudioClip hiss;
        [SerializeField] private AudioSource feedingSound;

        private Flashlight flashlight;
        private LureLamp lamp;
        private State state;
        private Vector3 home;
        private Vector3 guess;
        private float frenzy;
        private float stateTime;

        public override bool IsHunting => state == State.HuntLight || state == State.Sniff;

        protected override void Awake()
        {
            base.Awake();
            flashlight = Player.GetComponent<Flashlight>();
            Sound.SetUpDistance(feedingSound);
        }

        private void Start()
        {
            home = lair.position;
            Enter(State.Lurk);
        }

        private void Update()
        {
            if (JumpscareCamera.IsPlayerCaught)
            {
                return;
            }

            stateTime += Time.deltaTime;
            bool seesFlashlight = flashlight.IsShining && DistanceToPlayer <= (state == State.Feed ? distractRange : senseRange);
            frenzy = Mathf.MoveTowards(frenzy, seesFlashlight ? 1f : 0f, Time.deltaTime / frenzyTime);

            if (PrefersLamp(seesFlashlight))
            {
                Enter(State.GoToLamp);
            }
            else if (seesFlashlight && state != State.HuntLight && state != State.GoToLamp)
            {
                Enter(State.HuntLight);
            }

            Act(seesFlashlight);
            SetVoice(Agent.velocity.sqrMagnitude > 1f);
            TryCatch(reach);
        }

        private void Act(bool seesFlashlight)
        {
            float speed = Mathf.Lerp(calmSpeed, frenzySpeed, frenzy);

            switch (state)
            {
                case State.Lurk:
                    GoTo(home, calmSpeed);
                    break;

                case State.HuntLight:
                    if (seesFlashlight)
                    {
                        Vector3 heading = new Vector3(Player.Velocity.x, 0f, Player.Velocity.z);
                        guess = PlayerPosition + heading * guessTime;
                        Rig.LookTarget = PlayerPosition + Vector3.up * 3f;
                        GoTo(PlayerPosition, speed);
                    }
                    else
                    {
                        Enter(State.Sniff);
                    }

                    break;

                case State.Sniff:
                    GoTo(guess, speed);
                    if (HasArrived(ArrivalDistance) && stateTime >= sniffTime)
                    {
                        Enter(State.Lurk);
                    }

                    break;

                case State.GoToLamp:
                    GoTo(lamp.transform.position, frenzySpeed * 0.8f);
                    if (HasArrived(ArrivalDistance) && stateTime > 0.2f)
                    {
                        Enter(State.Feed);
                    }

                    break;

                case State.Feed:
                    TurnTowards(lamp.transform.position, 180f);
                    if (stateTime >= feedTime)
                    {
                        lamp.Break();
                        home = transform.position;
                        Enter(State.Lurk);
                    }

                    break;
            }
        }

        /// <summary>It goes for whichever light is closest, and picks a lamp to go to if that is one.</summary>
        private bool PrefersLamp(bool seesFlashlight)
        {
            bool isBusy = state == State.GoToLamp || state == State.Feed;
            if (isBusy || !TryFindLamp(out LureLamp nearest))
            {
                return false;
            }

            bool isCloser = FlatDistance(transform.position, nearest.transform.position) < DistanceToPlayer;
            if (seesFlashlight && !isCloser)
            {
                return false;
            }

            lamp = nearest;
            return true;
        }

        private bool TryFindLamp(out LureLamp nearest)
        {
            nearest = null;
            float nearestDistance = senseRange;
            foreach (LureLamp candidate in LureLamp.All)
            {
                float distance = FlatDistance(transform.position, candidate.transform.position);
                if (candidate.IsLit && distance < nearestDistance)
                {
                    nearest = candidate;
                    nearestDistance = distance;
                }
            }

            return nearest != null;
        }

        private void Enter(State next)
        {
            state = next;
            stateTime = 0f;
            Rig.JawOpen = next == State.HuntLight || next == State.Feed ? 1f : 0.15f;
            Rig.Raise = next == State.Feed ? 1f : 0f;
            Rig.LookTarget = next == State.GoToLamp || next == State.Feed ? lamp.transform.position : null;

            if (next == State.Feed)
            {
                StandStill();
                feedingSound.Play();
            }
            else
            {
                feedingSound.Stop();
            }

            if (next == State.HuntLight || next == State.GoToLamp)
            {
                Sound.Play(hiss, transform.position, 0.9f, Random.Range(0.9f, 1.1f));
            }
        }
    }
}
