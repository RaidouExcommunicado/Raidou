using UnityEngine;
using UnityEngine.AI;

namespace Raidou.Enemies
{
    /// <summary>Ranged enemy that patrols, chases and fires projectiles. Not used by any scene or prefab yet.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyBehaviour : MonoBehaviour
    {
        private const float WalkPointReachedDistance = 1f;
        private const float ProjectileForwardForce = 32f;
        private const float ProjectileUpwardForce = 8f;
        private const float DestroyDelay = 0.5f;

        [Header("Patrol")]
        [SerializeField] private float walkPointRange;
        [SerializeField] private LayerMask whatIsGround;

        [Header("Attack")]
        [SerializeField] private float sightRange;
        [SerializeField] private float attackRange;
        [SerializeField] private float timeBetweenAttacks;
        [SerializeField] private GameObject projectile;
        [SerializeField] private LayerMask whatIsPlayer;

        [Header("Health")]
        [SerializeField] private float health;

        private NavMeshAgent agent;
        private Transform player;
        private Vector3 walkPoint;
        private bool hasWalkPoint;
        private bool hasAttacked;

        private void Awake()
        {
            player = GameObject.Find("Player").transform;
            agent = GetComponent<NavMeshAgent>();
        }

        private void Update()
        {
            bool isInSightRange = Physics.CheckSphere(transform.position, sightRange, whatIsPlayer);
            bool isInAttackRange = Physics.CheckSphere(transform.position, attackRange, whatIsPlayer);

            if (isInSightRange && isInAttackRange)
            {
                AttackPlayer();
            }
            else if (isInSightRange)
            {
                ChasePlayer();
            }
            else if (!isInAttackRange)
            {
                Patrol();
            }
        }

        public void TakeDamage(int damage)
        {
            health -= damage;

            if (health <= 0f)
            {
                Invoke(nameof(DestroyEnemy), DestroyDelay);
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

            if (Physics.Raycast(walkPoint, -transform.up, Mathf.Infinity, whatIsGround))
            {
                hasWalkPoint = true;
            }
        }

        private void ChasePlayer()
        {
            agent.SetDestination(player.position);
        }

        private void AttackPlayer()
        {
            // Stand still while attacking.
            agent.SetDestination(transform.position);
            transform.LookAt(player);

            if (hasAttacked)
            {
                return;
            }

            Rigidbody body = Instantiate(projectile, transform.position, Quaternion.identity).GetComponent<Rigidbody>();
            body.AddForce(transform.forward * ProjectileForwardForce, ForceMode.Impulse);
            body.AddForce(transform.up * ProjectileUpwardForce, ForceMode.Impulse);

            hasAttacked = true;
            Invoke(nameof(ResetAttack), timeBetweenAttacks);
        }

        private void ResetAttack()
        {
            hasAttacked = false;
        }

        private void DestroyEnemy()
        {
            Destroy(gameObject);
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
