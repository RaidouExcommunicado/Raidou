using System.Collections;
using Raidou.Core;
using Raidou.Interaction;
using Raidou.Player;
using UnityEngine;
using UnityEngine.Events;

namespace Raidou.Companions
{
    /// <summary>
    /// A hand pump with a rocking beam, made for two people who face each other. The pressure only rises while the player holds
    /// on to one end with grab and the companion works the other, and it sinks again when the player lets go.
    /// Needs a trigger collider where the player reaches for the beam.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class TeamPump : HelpSpot, IPullable
    {
        private const float ReadyDistance = 1f;
        private const float AloneShare = 0.25f;

        [Tooltip("Where the player stands, with the blue arrow pointing at the pump.")]
        [SerializeField] private Transform playerPlace;
        [Tooltip("Where the companion stands, with the blue arrow pointing at the pump.")]
        [SerializeField] private Transform companionPlace;
        [Tooltip("How long both have to pump, in seconds.")]
        [SerializeField] private float workTime = 6f;
        [Tooltip("How quickly the pressure sinks when nobody pumps, compared to pumping.")]
        [SerializeField] private float leak = 0.5f;
        [Tooltip("Nothing happens before this is unlocked, for example by a puzzle.")]
        [SerializeField] private bool isLocked;

        [Header("Look")]
        [Tooltip("The beam rocks around its blue arrow.")]
        [SerializeField] private Transform beam;
        [SerializeField] private Transform playerGrip;
        [SerializeField] private Transform companionGrip;
        [SerializeField] private float beamAngle = 17f;
        [SerializeField] private float strokeTime = 1.1f;
        [Tooltip("Turns around its blue arrow as the pressure rises.")]
        [SerializeField] private Transform needle;
        [SerializeField] private float needleAngle = -240f;
        [Tooltip("Optional. Lights up once the pump is unlocked.")]
        [SerializeField] private GameObject readyLight;

        [Header("Sound")]
        [SerializeField] private AudioClip strokeSound;
        [SerializeField] private AudioClip stuckSound;
        [SerializeField] private AudioClip doneSound;

        [SerializeField] private UnityEvent onDone;

        private PlayerTeamwork player;
        private Companion helper;
        private float work;
        private float stroke;
        private bool isPlayerPumping;
        private bool wasDown;

        /// <summary>From 0 (no pressure) to 1 (done).</summary>
        public float Progress => work / workTime;

        private void Start()
        {
            player = GameObject.FindGameObjectWithTag(GameTags.Player).GetComponent<PlayerTeamwork>();
            if (readyLight != null)
            {
                readyLight.SetActive(!isLocked);
            }
        }

        private void Update()
        {
            if (IsDone)
            {
                return;
            }

            isPlayerPumping &= player.IsWorking;
            bool isMoving = isPlayerPumping && helper != null;
            work = Mathf.Clamp(work + (isMoving ? Time.deltaTime : -Time.deltaTime * leak), 0f, workTime);
            Rock(isMoving);
            needle.localRotation = Quaternion.AngleAxis(Progress * needleAngle, Vector3.forward);
            if (work >= workTime)
            {
                IsDone = true;
                isPlayerPumping = false;
                player.Release();
                Sound.Play(doneSound, transform.position);
                onDone.Invoke();
            }
        }

        public void Unlock()
        {
            isLocked = false;
            if (readyLight != null)
            {
                readyLight.SetActive(true);
            }
        }

        public void Pull()
        {
            if (IsDone)
            {
                return;
            }

            if (isLocked || helper == null)
            {
                Sound.Play(stuckSound, transform.position); // Too stiff for one.
            }

            if (!isLocked)
            {
                isPlayerPumping = true;
                player.WorkAt(playerPlace.position, playerPlace.forward);
            }
        }

        public override IEnumerator Help(Companion companion)
        {
            yield return companion.GoTo(companionPlace.position, 13f);
            while (!IsDone && !HasLeft(companion))
            {
                Explain(companion);
                bool isReady = Vector3.Distance(companion.transform.position, companionPlace.position) < ReadyDistance;
                helper = isReady ? companion : null;
                companion.StandFacing(companionPlace.forward, wasDown && isPlayerPumping ? BodyPose.Move : BodyPose.OfferStep);
                companion.Look.ReachFor(companionGrip.position);
                yield return null;
            }

            helper = null;
        }

        protected override bool IsWanted(Companion companion)
        {
            return !isLocked && base.IsWanted(companion);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            helper = null;
        }

        /// <summary>One end goes down while the other comes up. Alone, the beam only gives a little.</summary>
        private void Rock(bool isMoving)
        {
            stroke = isMoving ? stroke + Time.deltaTime / strokeTime : Mathf.MoveTowards(stroke, Mathf.Round(stroke), Time.deltaTime);
            float swing = Mathf.Sin(stroke * Mathf.PI * 2f);
            if (isPlayerPumping && !isMoving)
            {
                swing = AloneShare * Mathf.Abs(Mathf.Sin(Time.time * 5f));
            }

            beam.localRotation = Quaternion.AngleAxis(swing * beamAngle, Vector3.forward);
            if (!isPlayerPumping)
            {
                return;
            }

            bool isDown = playerGrip.position.y < beam.position.y;
            player.SetWorkPose(isDown ? BodyPose.OfferStep : BodyPose.Move);
            player.ReachFor(playerGrip.position);
            if (isMoving && isDown != wasDown)
            {
                Sound.Play(strokeSound, transform.position, 0.8f, 0.85f + Progress * 0.35f);
            }

            wasDown = isDown;
        }
    }
}
