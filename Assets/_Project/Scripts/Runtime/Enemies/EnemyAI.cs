using System.Collections;
using Raidou.Core;
using Raidou.Player;
using Raidou.Scares;
using UnityEngine;
using UnityEngine.AI;

namespace Raidou.Enemies
{
    /// <summary>Patrols at random, investigates noises, chases the player on sight, and ends the game on contact. Freezes in the player's light.</summary>
    public class EnemyAI : MonoBehaviour
    {
        private const float CheckInterval = 0.1f;
        private const float WalkPointReachedDistance = 1f;
        private const float NoiseSearchDistance = 15f;

        [Header("Patrol")]
        [SerializeField] private float walkPointRange;
        [SerializeField] private LayerMask groundMask;

        [Header("Proximity")]
        [SerializeField] private float sightRange;
        [SerializeField] private float attackRange;
        [SerializeField] private LayerMask playerMask;

        [Header("Field of view")]
        [SerializeField] private float radius;
        [Range(0, 360)]
        [SerializeField] private float angle;
        [SerializeField] private LayerMask targetMask;
        [SerializeField] private LayerMask obstructionMask;

        [Header("Light")]
        [Tooltip("Stands still while the flashlight is on it, and comes after the player once it is not.")]
        [SerializeField] private bool freezesInLight = true;
        [Tooltip("How long it keeps chasing after the light leaves it, even if the player sneaks.")]
        [SerializeField] private float alertTime = 4f;

        [Header("Target")]
        [SerializeField] private Transform player;

        private NavMeshAgent agent;
        private PlayerController playerController;
        private Flashlight flashlight;
        private Animator animator;
        private Collider body;
        private Vector3 walkPoint;
        private bool hasWalkPoint;
        private float alertUntil;

        public float Radius => radius;
        public float Angle => angle;
        public Transform Player => player;
        public bool CanSeePlayer { get; private set; }
        /// <summary>True while the flashlight holds this enemy still. It is harmless until the light leaves it.</summary>
        public bool IsFrozen { get; private set; }
        private bool IsAlert => Time.time < alertUntil;
        private NavMeshQueryFilter NavFilter => new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };

        private void OnEnable()
        {
            Noise.Heard += InvestigateNoise;
        }

        private void OnDisable()
        {
            Noise.Heard -= InvestigateNoise;
        }

        private void Start()
        {
            playerController = GameObject.FindGameObjectWithTag(GameTags.Player).GetComponent<PlayerController>();
            flashlight = playerController.GetComponent<Flashlight>();
            agent = GetComponent<NavMeshAgent>();
            animator = GetComponentInChildren<Animator>();
            body = GetComponent<Collider>();

            StartCoroutine(CheckSurroundingsRoutine());
        }

        private void Update()
        {
            bool isLit = freezesInLight && flashlight.Illuminates(body.bounds);
            if (isLit != IsFrozen)
            {
                SetFrozen(isLit);
            }
        }

        private void SetFrozen(bool frozen)
        {
            IsFrozen = frozen;
            agent.isStopped = frozen;

            if (animator != null)
            {
                animator.speed = frozen ? 0f : 1f;
            }

            if (frozen)
            {
                agent.velocity = Vector3.zero;
            }
            else
            {
                alertUntil = Time.time + alertTime;
            }
        }

        private IEnumerator CheckSurroundingsRoutine()
        {
            WaitForSeconds wait = new WaitForSeconds(CheckInterval);

            while (true)
            {
                yield return wait;
                if (!IsFrozen && !JumpscareCamera.IsPlayerCaught)
                {
                    ReactToProximity();
                }

                // It may just have caught the player.
                if (!IsFrozen && !JumpscareCamera.IsPlayerCaught)
                {
                    LookForPlayer();
                }
            }
        }

        private void ReactToProximity()
        {
            bool isInSightRange = Physics.CheckSphere(transform.position, sightRange, playerMask);
            bool isInAttackRange = Physics.CheckSphere(transform.position, attackRange, playerMask);

            if (isInSightRange && isInAttackRange)
            {
                KillPlayer();
            }
            else if (IsAlert || (isInSightRange && !playerController.IsCrouching))
            {
                ChasePlayer();
            }
            else if (isInSightRange || (!isInAttackRange && !CanSeePlayer))
            {
                Patrol();
            }
        }

        private void LookForPlayer()
        {
            CanSeePlayer = FieldOfView.CanSeeTarget(transform, radius, angle, targetMask, obstructionMask);
            if (CanSeePlayer)
            {
                ChasePlayer();
            }
        }

        private void Patrol()
        {
            if (!hasWalkPoint)
            {
                SearchWalkPoint();
            }

            if (hasWalkPoint)
            {
                agent.SetDestination(walkPoint);
            }

            if (Vector3.Distance(transform.position, walkPoint) < WalkPointReachedDistance)
            {
                hasWalkPoint = false;
            }
        }

        private void SearchWalkPoint()
        {
            float randomZ = Random.Range(-walkPointRange, walkPointRange);
            float randomX = Random.Range(-walkPointRange, walkPointRange);
            walkPoint = transform.position + new Vector3(randomX, 0f, randomZ);

            if (Physics.Raycast(walkPoint, -transform.up, Mathf.Infinity, groundMask))
            {
                hasWalkPoint = true;
            }
        }

        private void InvestigateNoise(NoiseInfo noise)
        {
            if (Vector3.Distance(transform.position, noise.Position) > noise.Radius ||
                !NavMesh.SamplePosition(noise.Position, out NavMeshHit hit, NoiseSearchDistance, NavFilter))
            {
                return;
            }

            // Ignore sounds from places the enemy cannot walk to, or it would wait there forever.
            NavMeshPath path = new NavMeshPath();
            if (agent.CalculatePath(hit.position, path) && path.status == NavMeshPathStatus.PathComplete)
            {
                walkPoint = new Vector3(hit.position.x, transform.position.y, hit.position.z);
                hasWalkPoint = true;
            }
        }

        private void ChasePlayer()
        {
            agent.SetDestination(player.position);
        }

        private void KillPlayer()
        {
            JumpscareCamera.CatchPlayer(GetComponent<JumpscareFace>());
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, attackRange);
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, sightRange);
        }
    }
}
