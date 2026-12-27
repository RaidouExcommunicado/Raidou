using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>Makes the Dustman's breath visible: dust streams into its mouth or out of it, everywhere the draught reaches.</summary>
    public class DustmanBreath : MonoBehaviour
    {
        private const float LowestDust = 0.6f;
        private const float NearestDust = 5f;

        [SerializeField] private Transform mouth;
        [Tooltip("Soft clouds.")]
        [SerializeField] private ParticleSystem clouds;
        [Tooltip("Fine specks.")]
        [SerializeField] private ParticleSystem specks;
        [SerializeField] private float cloudsPerSecond = 34f;
        [SerializeField] private float specksPerSecond = 170f;
        [SerializeField] private float distance = 62f;
        [Tooltip("Half the width of the stream, in degrees.")]
        [SerializeField] private float angle = 40f;
        [SerializeField] private float airSpeed = 34f;
        [SerializeField] private LayerMask wallMask = (1 << 6) | (1 << 7);

        private float strength;
        private float cloudsDue;
        private float specksDue;

        /// <summary>Below 0 it breathes in, above 0 it breathes out, and 0 is still.</summary>
        public void Blow(float newStrength)
        {
            strength = newStrength;
        }

        private void Update()
        {
            if (strength == 0f)
            {
                return;
            }

            float amount = Mathf.Abs(strength) * Time.deltaTime;
            for (cloudsDue += cloudsPerSecond * amount; cloudsDue >= 1f; cloudsDue--)
            {
                Emit(clouds, Random.Range(2.5f, 6f));
            }

            for (specksDue += specksPerSecond * amount; specksDue >= 1f; specksDue--)
            {
                Emit(specks, Random.Range(0.12f, 0.35f));
            }
        }

        private void Emit(ParticleSystem system, float size)
        {
            Vector2 aside = Random.insideUnitCircle * angle;
            Vector3 direction = transform.rotation * Quaternion.Euler(aside.y * 0.35f, aside.x, 0f) * Vector3.forward;
            float far = Random.Range(NearestDust, distance);
            if (Physics.Raycast(mouth.position, direction, out RaycastHit wall, far, wallMask, QueryTriggerInteraction.Ignore))
            {
                far = wall.distance; // Behind cover the air is still. That is how the player can tell.
            }

            Vector3 end = mouth.position + direction * far;
            end.y = Mathf.Max(end.y, transform.position.y + LowestDust);
            bool isIn = strength < 0f;
            Vector3 from = isIn ? end : mouth.position;
            Vector3 path = (isIn ? mouth.position : end) - from;
            float speed = airSpeed * Mathf.Max(0.5f, Mathf.Abs(strength)) * Random.Range(0.8f, 1.2f);

            system.Emit(new ParticleSystem.EmitParams
            {
                position = from,
                velocity = path.normalized * speed,
                startLifetime = path.magnitude / speed,
                startSize = size,
            }, 1);
        }
    }
}
