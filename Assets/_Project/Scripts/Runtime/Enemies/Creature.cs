using System.Collections.Generic;
using Raidou.Core;
using Raidou.Player;
using Raidou.Scares;
using UnityEngine;
using UnityEngine.AI;

namespace Raidou.Enemies
{
    /// <summary>What the hunters of the lower bunker share: finding the player, moving, making sounds and catching.</summary>
    [RequireComponent(typeof(NavMeshAgent), typeof(JumpscareFace))]
    public abstract class Creature : MonoBehaviour
    {
        private const float MaxHeightDifference = 7f;
        private const float NavMeshSearchDistance = 14f;
        private const float MinDestinationChange = 0.5f;

        private static readonly List<Creature> Active = new List<Creature>();

        [Header("Body")]
        [SerializeField] private CreatureRig rig;
        [Tooltip("Loops while the creature is calm.")]
        [SerializeField] private AudioSource voice;
        [Tooltip("Layers that hide the player and stop the creature's hands.")]
        [SerializeField] private LayerMask wallMask = (1 << 6) | (1 << 7);

        public static IReadOnlyList<Creature> All => Active;
        /// <summary>True while it is after the player.</summary>
        public abstract bool IsHunting { get; }

        protected CreatureRig Rig => rig;
        protected AudioSource Voice => voice;
        protected LayerMask WallMask => wallMask;
        protected NavMeshAgent Agent { get; private set; }
        protected PlayerController Player { get; private set; }
        protected Vector3 PlayerPosition => Player.transform.position;
        protected float DistanceToPlayer => FlatDistance(transform.position, PlayerPosition);

        /// <summary>How much danger the creatures are to someone standing here, from 0 to 1. Hunting ones count double.</summary>
        public static float MeasureThreat(Vector3 position, float distance)
        {
            float highest = 0f;
            foreach (Creature creature in Active)
            {
                float closeness = 1f - Vector3.Distance(creature.transform.position, position) / distance;
                highest = Mathf.Max(highest, creature.IsHunting ? closeness * 1.5f : closeness * 0.7f);
            }

            return Mathf.Clamp01(highest);
        }

        protected virtual void Awake()
        {
            Agent = GetComponent<NavMeshAgent>();
            Player = GameObject.FindGameObjectWithTag(GameTags.Player).GetComponent<PlayerController>();
            if (voice != null)
            {
                Sound.SetUpDistance(voice);
            }
        }

        protected virtual void OnEnable()
        {
            Active.Add(this);
        }

        protected virtual void OnDisable()
        {
            Active.Remove(this);
        }

        protected static float FlatDistance(Vector3 a, Vector3 b)
        {
            return new Vector2(a.x - b.x, a.z - b.z).magnitude;
        }

        /// <summary>Ends the game if the player is within reach and no wall is in between.</summary>
        protected bool TryCatch(float reach)
        {
            bool isWithinReach = DistanceToPlayer <= reach && Mathf.Abs(PlayerPosition.y - transform.position.y) < MaxHeightDifference;
            if (!isWithinReach || JumpscareCamera.IsPlayerCaught)
            {
                return false;
            }

            Vector3 chest = PlayerPosition + Vector3.up * 2f;
            if (Physics.Linecast(transform.position + Vector3.up * 2f, chest, wallMask, QueryTriggerInteraction.Ignore))
            {
                return false;
            }

            JumpscareCamera.CatchPlayer(GetComponent<JumpscareFace>());
            return true;
        }

        /// <summary>Walks to the closest place to a point that it can stand on. Returns false if there is none.</summary>
        protected bool GoTo(Vector3 point, float speed)
        {
            if (!TryFindGround(point, out Vector3 ground))
            {
                return false;
            }

            Agent.speed = speed;
            Agent.isStopped = false;
            if (!Agent.hasPath || FlatDistance(Agent.destination, ground) > MinDestinationChange)
            {
                Agent.SetDestination(ground);
            }

            return true;
        }

        protected bool TryFindGround(Vector3 point, out Vector3 ground)
        {
            NavMeshQueryFilter filter = new NavMeshQueryFilter { agentTypeID = Agent.agentTypeID, areaMask = Agent.areaMask };
            bool isFound = NavMesh.SamplePosition(point, out NavMeshHit hit, NavMeshSearchDistance, filter);
            ground = hit.position;
            return isFound;
        }

        protected bool HasArrived(float distance = 1.5f)
        {
            return !Agent.pathPending && Agent.remainingDistance <= distance;
        }

        protected void StandStill()
        {
            Agent.isStopped = true;
            Agent.velocity = Vector3.zero;
        }

        protected void TurnTowards(Vector3 point, float degreesPerSecond)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.01f)
            {
                Quaternion target = Quaternion.LookRotation(direction);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, degreesPerSecond * Time.deltaTime);
            }
        }

        protected void SetVoice(bool isOn)
        {
            if (voice != null && voice.isPlaying != isOn)
            {
                if (isOn)
                {
                    voice.Play();
                }
                else
                {
                    voice.Stop();
                }
            }
        }
    }
}
