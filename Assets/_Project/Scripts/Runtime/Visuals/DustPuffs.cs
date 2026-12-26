using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>Clouds of dust from the floor. Anything can kick one up, for example a footstep or a heavy landing.</summary>
    public class DustPuffs : MonoBehaviour
    {
        private const float WeakestGust = 0.2f;

        private static DustPuffs active;

        [Tooltip("Soft clouds that spread over the floor.")]
        [SerializeField] private ParticleSystem clouds;
        [Tooltip("Fine specks that hang in the air for a while.")]
        [SerializeField] private ParticleSystem specks;
        [Tooltip("The dust in the air that a strong kick blows away.")]
        [SerializeField] private FloatingDust[] air;

        [Header("A kick of strength 1")]
        [SerializeField] private int cloudCount = 26;
        [SerializeField] private int speckCount = 60;
        [SerializeField] private float cloudSize = 7.5f;
        [SerializeField] private float spreadSpeed = 13f;
        [SerializeField] private float gustReach = 18f;
        [SerializeField] private float gustSpeed = 14f;

        private void OnEnable()
        {
            active = this;
        }

        private void OnDisable()
        {
            if (active == this)
            {
                active = null;
            }
        }

        /// <summary>Kicks up dust at a spot on the floor. 0.1 is a soft step, 0.3 a running step and 1 a crash.</summary>
        /// <param name="drift">Speed the dust takes over from whatever kicked it up.</param>
        public static void Kick(Vector3 position, float strength, Vector3 drift = default)
        {
            if (active != null && strength > 0f)
            {
                active.Emit(position, Mathf.Clamp01(strength), drift);
            }
        }

        private void Emit(Vector3 position, float strength, Vector3 drift)
        {
            float spread = Mathf.Sqrt(strength);
            int count = Mathf.CeilToInt(cloudCount * strength);
            float firstAngle = Random.value * 360f;
            for (int i = 0; i < count; i++)
            {
                Vector3 outward = Quaternion.Euler(0f, firstAngle + 360f * i / count + Random.Range(-20f, 20f), 0f) * Vector3.forward;
                float size = cloudSize * spread * Random.Range(0.7f, 1.2f);
                ParticleSystem.EmitParams cloud = new ParticleSystem.EmitParams
                {
                    position = position + outward * (spread * 0.8f) + Vector3.up * (size * 0.25f),
                    velocity = outward * (spreadSpeed * strength * Random.Range(0.6f, 1.1f)) + Vector3.up * Random.Range(0.4f, 1.6f) + drift,
                    startSize = size,
                    startColor = new Color(1f, 1f, 1f, Mathf.Lerp(0.35f, 1f, spread)),
                };
                clouds.Emit(cloud, 1);
            }

            count = Mathf.CeilToInt(speckCount * strength);
            for (int i = 0; i < count; i++)
            {
                Vector3 direction = Random.insideUnitSphere;
                direction.y = Mathf.Abs(direction.y) + 0.35f;
                ParticleSystem.EmitParams speck = new ParticleSystem.EmitParams
                {
                    position = position + new Vector3(direction.x, 0.2f, direction.z) * spread,
                    velocity = direction * Mathf.Lerp(4f, 16f, strength) + drift,
                };
                specks.Emit(speck, 1);
            }

            if (strength >= WeakestGust)
            {
                foreach (FloatingDust dust in air)
                {
                    dust.Blow(position, gustReach * spread, gustSpeed * strength);
                }
            }
        }
    }
}
