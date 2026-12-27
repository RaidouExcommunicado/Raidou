using Raidou.Enemies;
using Raidou.Scares;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>Blinks, and widens the eyes in fear when an enemy is near or something holds the player.</summary>
    [RequireComponent(typeof(PlayerSnare))]
    public class PlayerFace : MonoBehaviour
    {
        private const float FullWeight = 100f;

        [SerializeField] private SkinnedMeshRenderer face;
        [Tooltip("How close an enemy has to be before it shows on the face.")]
        [SerializeField] private float fearDistance = 45f;
        [SerializeField] private float blinkTime = 0.16f;
        [Tooltip("Shortest and longest time between two blinks.")]
        [SerializeField] private Vector2 blinkPause = new Vector2(1.5f, 5f);

        private EnemyAI[] enemies;
        private PlayerSnare snare;
        private int blinkShape;
        private int fearShape;
        private float nextBlink;
        private float fear;

        /// <summary>From 0 (calm) to 1 (terrified).</summary>
        public float Fear => fear;

        private void Awake()
        {
            snare = GetComponent<PlayerSnare>();
            blinkShape = face.sharedMesh.GetBlendShapeIndex("Blink");
            fearShape = face.sharedMesh.GetBlendShapeIndex("Fear");
            enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
            nextBlink = Time.time + blinkPause.x;
        }

        private void Update()
        {
            fear = Mathf.MoveTowards(fear, MeasureFear(), Time.deltaTime * 3f);

            float blink = Mathf.Clamp01(1f - Mathf.Abs((Time.time - nextBlink) / blinkTime * 2f - 1f));
            if (Time.time > nextBlink + blinkTime)
            {
                nextBlink = Time.time + Random.Range(blinkPause.x, blinkPause.y) * (1f + fear);
            }

            face.SetBlendShapeWeight(blinkShape, blink * FullWeight);
            face.SetBlendShapeWeight(fearShape, fear * (1f - blink) * FullWeight);
        }

        private float MeasureFear()
        {
            if (JumpscareCamera.IsPlayerCaught || snare.IsCaught)
            {
                return 1f;
            }

            float highest = Threat.Measure(transform.position, fearDistance);
            foreach (EnemyAI enemy in enemies)
            {
                if (enemy != null && enemy.isActiveAndEnabled)
                {
                    float closeness = 1f - Vector3.Distance(enemy.transform.position, transform.position) / fearDistance;
                    highest = Mathf.Max(highest, enemy.CanSeePlayer ? closeness * 2f : closeness);
                }
            }

            return Mathf.Clamp01(highest);
        }
    }
}
