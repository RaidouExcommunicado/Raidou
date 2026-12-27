using Raidou.Core;
using Raidou.Player;
using Raidou.Scares;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>
    /// The robot that taught Gabe manners, and the sixth house rule: look at me when I speak.
    /// She rushes at a player who looks away and stands still while they look at her. But staring is rude:
    /// it fills her temper, and when that boils over she charges no matter who looks, until something hides the player from her.
    /// Every outburst leaves her with less patience.
    /// </summary>
    public class GovernessAI : Creature
    {
        private const float FaceHeight = 9.4f;
        private const float PlayerHead = 3.6f;

        private enum State { Waiting, Rising, Stalking, Outburst, Composing }

        [Header("Being looked at")]
        [Tooltip("How close to her the player has to look, in degrees.")]
        [SerializeField] private float lookAngle = 30f;
        [Tooltip("From farther away she does not feel looked at.")]
        [SerializeField] private float lookDistance = 100f;
        [Tooltip("How long she can be stared at before she loses her temper, in seconds.")]
        [SerializeField] private float patience = 2.5f;
        [Tooltip("How much patience each outburst costs her.")]
        [SerializeField] private float patienceLoss = 0.5f;
        [SerializeField] private float shortestPatience = 1.1f;
        [Tooltip("How long she needs to calm down completely, in seconds.")]
        [SerializeField] private float calmTime = 4.5f;
        [Tooltip("The least a glance counts, in seconds. It keeps quick flicking from holding her forever.")]
        [SerializeField] private float glanceCost = 0.3f;

        [Header("Movement")]
        [Tooltip("For one that is switched on in the middle of a chase.")]
        [SerializeField] private bool startsAwake;
        [SerializeField] private float riseTime = 1.6f;
        [SerializeField] private float rushSpeed = 16f;
        [SerializeField] private float reach = 3.4f;

        [Header("Outburst")]
        [SerializeField] private float shriekTime = 0.55f;
        [SerializeField] private float outburstSpeed = 27f;
        [SerializeField] private float outburstTime = 2.6f;
        [Tooltip("How long the player has to be out of her sight before she gives up.")]
        [SerializeField] private float loseSightTime = 0.35f;
        [Tooltip("How long she straightens her dress after the first outburst. Each one makes it shorter.")]
        [SerializeField] private float composeTime = 3f;
        [SerializeField] private float shortestCompose = 1f;

        [Header("Look and sound")]
        [SerializeField] private TemperGlow temper;
        [SerializeField] private AudioClip stare;
        [SerializeField] private AudioClip shriek;
        [SerializeField] private AudioClip compose;

        private PlayerAim aim;
        private State state;
        private float stateTime;
        private float anger;
        private float hiddenTime;
        private float glanceLeft;
        private int outbursts;
        private bool isWatched;

        public override bool IsHunting => state == State.Stalking && !isWatched || state == State.Outburst;
        public bool IsWatched => isWatched;
        /// <summary>From 0, calm, to 1, furious.</summary>
        public float Anger => anger;
        public float Patience => patience;
        public int Outbursts => outbursts;

        private Vector3 Face => transform.position + Vector3.up * FaceHeight;

        private void Start()
        {
            aim = Player.GetComponent<PlayerAim>();
            Enter(startsAwake ? State.Rising : State.Waiting);
        }

        private void Update()
        {
            if (JumpscareCamera.IsPlayerCaught || Time.deltaTime <= 0f)
            {
                return;
            }

            stateTime += Time.deltaTime;
            Act();

            bool canCatch = IsHunting && (state != State.Outburst || stateTime > shriekTime);
            if (canCatch)
            {
                TryCatch(reach);
            }
        }

        /// <summary>Somebody interrupts her lesson.</summary>
        public void Wake()
        {
            if (state == State.Waiting)
            {
                Enter(State.Rising);
            }
        }

        private void Act()
        {
            switch (state)
            {
                case State.Rising:
                    TurnTowards(PlayerPosition, 200f);
                    if (stateTime >= riseTime)
                    {
                        Enter(State.Stalking);
                    }

                    break;

                case State.Stalking:
                    Stalk();
                    break;

                case State.Outburst:
                    Charge();
                    break;

                case State.Composing:
                    anger = Mathf.MoveTowards(anger, 0f, Time.deltaTime);
                    if (stateTime >= composeTime)
                    {
                        composeTime = Mathf.Max(shortestCompose, composeTime * 0.7f);
                        Enter(State.Stalking);
                    }

                    break;
            }

            temper.Anger = state == State.Outburst ? 1f : anger;
        }

        private void Stalk()
        {
            bool isSeen = IsSeen();
            if (isSeen && !isWatched)
            {
                glanceLeft = glanceCost;
            }

            // A glance goes on counting for a moment, even if the player already looks away.
            glanceLeft -= Time.deltaTime;
            bool isIrritated = isSeen || glanceLeft > 0f;
            anger = isIrritated
                ? anger + Time.deltaTime / patience
                : Mathf.MoveTowards(anger, 0f, Time.deltaTime / calmTime);

            if (anger >= 1f)
            {
                Enter(State.Outburst);
                return;
            }

            SetWatched(isSeen);
            if (!isSeen)
            {
                GoTo(PlayerPosition, rushSpeed);
            }
        }

        private void Charge()
        {
            TurnTowards(PlayerPosition, 720f);
            if (stateTime < shriekTime)
            {
                return;
            }

            GoTo(PlayerPosition, outburstSpeed);
            hiddenTime = HasClearView() ? 0f : hiddenTime + Time.deltaTime;
            if (hiddenTime >= loseSightTime || stateTime >= shriekTime + outburstTime)
            {
                Enter(State.Composing);
            }
        }

        private bool IsSeen()
        {
            return DistanceToPlayer <= lookDistance && aim.IsLookingAt(Face, lookAngle) && HasClearView();
        }

        private bool HasClearView()
        {
            return !Physics.Linecast(PlayerPosition + Vector3.up * PlayerHead, Face, WallMask, QueryTriggerInteraction.Ignore);
        }

        /// <summary>Looked at, she stops in the middle of a step, not even breathing.</summary>
        private void SetWatched(bool isNowWatched)
        {
            if (isNowWatched == isWatched)
            {
                return;
            }

            isWatched = isNowWatched;
            Rig.enabled = !isWatched;
            SetVoice(!isWatched);
            if (isWatched)
            {
                StandStill();
                Sound.Play(stare, Face, 0.6f, 1f + anger * 0.5f);
            }
        }

        private void Enter(State next)
        {
            if (isWatched)
            {
                SetWatched(false);
            }

            state = next;
            stateTime = 0f;
            hiddenTime = 0f;
            glanceLeft = 0f;

            SetVoice(next == State.Stalking);
            Rig.Reach = next == State.Stalking || next == State.Outburst ? 1f : 0f;
            Rig.JawOpen = next == State.Outburst ? 1f : 0f;
            Rig.Slump = next == State.Waiting || next == State.Composing ? 0.5f : 0f;

            if (next != State.Stalking)
            {
                StandStill();
            }

            switch (next)
            {
                case State.Outburst:
                    outbursts++;
                    patience = Mathf.Max(shortestPatience, patience - patienceLoss);
                    Sound.Play(shriek, Face);
                    CameraShake.Shake(0.5f);
                    break;
                case State.Composing:
                    Sound.Play(compose, Face, 0.8f);
                    break;
            }
        }
    }
}
