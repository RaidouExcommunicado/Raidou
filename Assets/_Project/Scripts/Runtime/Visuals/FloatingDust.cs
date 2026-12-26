using Raidou.Core;
using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>
    /// Keeps the air in front of the camera full of dust. The player's body pushes it aside and pulls it along behind them,
    /// and it slowly comes to rest again. Dust that leaves the box on one side comes back in on the other.
    /// </summary>
    [RequireComponent(typeof(ParticleSystem))]
    public class FloatingDust : MonoBehaviour
    {
        private const float BodyHeight = 2.5f;
        private const float FastestWalk = 60f; // Anything faster was a jump to another place.
        private const float Grip = 14f;
        private const float DepthBelowFeet = 5f;

        private static readonly int CenterId = Shader.PropertyToID("_AreaCenter");
        private static readonly int HalfSizeId = Shader.PropertyToID("_AreaHalfSize");

        [Tooltip("The box of air that is kept dusty, in front of the camera.")]
        [SerializeField] private Vector3 area = new Vector3(110f, 50f, 60f);
        [Tooltip("How far in front of the camera the middle of the box is.")]
        [SerializeField] private float distance = 62f;

        [Header("Stirred by the player")]
        [SerializeField] private float reach = 7f;
        [Tooltip("How much of the player's speed the dust next to them picks up.")]
        [SerializeField] private float strength = 0.6f;
        [Tooltip("How much of the player's speed lifts the dust.")]
        [SerializeField] private float lift = 0.12f;
        [Tooltip("Seconds until stirred dust has mostly calmed down.")]
        [SerializeField] private float calmTime = 1.6f;

        private ParticleSystem system;
        private ParticleSystemRenderer look;
        private MaterialPropertyBlock areaLook;
        private ParticleSystem.Particle[] dust;
        private Transform view;
        private Transform player;
        private Vector3 lastPlayerPosition;
        private Vector3 gustOrigin;
        private float gustReach;
        private float gustSpeed;

        private void Start()
        {
            system = GetComponent<ParticleSystem>();
            look = GetComponent<ParticleSystemRenderer>();
            areaLook = new MaterialPropertyBlock();
            view = Camera.main.transform;
            GameObject found = GameObject.FindGameObjectWithTag(GameTags.Player);
            player = found != null ? found.transform : view;
            lastPlayerPosition = player.position;
            Fill();
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f)
            {
                return;
            }

            Vector3 center = Center();
            Vector3 body = player.position + Vector3.up * BodyHeight;
            Vector3 move = (player.position - lastPlayerPosition) / Time.deltaTime;
            lastPlayerPosition = player.position;
            if (move.magnitude > FastestWalk)
            {
                move = Vector3.zero;
            }

            float calm = Mathf.Exp(-Time.deltaTime / calmTime);
            int count = system.GetParticles(dust);
            for (int i = 0; i < count; i++)
            {
                Vector3 position = center + Wrap(dust[i].position - center);
                Vector3 velocity = Stir(dust[i].velocity * calm, position - body, move);
                dust[i].velocity = velocity + Gust(position);
                dust[i].position = position;
            }

            system.SetParticles(dust, count);
            gustSpeed = 0f;

            areaLook.SetVector(CenterId, center);
            areaLook.SetVector(HalfSizeId, area * 0.5f);
            look.SetPropertyBlock(areaLook);
        }

        /// <summary>Blows the dust away from a spot, for example where something heavy lands.</summary>
        public void Blow(Vector3 origin, float radius, float speed)
        {
            if (speed > gustSpeed)
            {
                gustOrigin = origin;
                gustReach = radius;
                gustSpeed = speed;
            }
        }

        private void Fill()
        {
            int count = system.main.maxParticles;
            dust = new ParticleSystem.Particle[count];
            system.Emit(count);
            count = system.GetParticles(dust);
            Vector3 center = Center();
            for (int i = 0; i < count; i++)
            {
                Vector3 share = new Vector3(Random.value - 0.5f, Random.value - 0.5f, Random.value - 0.5f);
                dust[i].position = center + Vector3.Scale(share, area);
            }

            system.SetParticles(dust, count);
        }

        /// <summary>The middle of the box. The box does not reach far below the player's feet, where there is only floor and darkness.</summary>
        private Vector3 Center()
        {
            Vector3 center = view.position + view.forward * distance;
            center.y = Mathf.Max(center.y, player.position.y - DepthBelowFeet + area.y * 0.5f);
            return center;
        }

        private Vector3 Wrap(Vector3 offset)
        {
            offset.x -= area.x * Mathf.Round(offset.x / area.x);
            offset.y -= area.y * Mathf.Round(offset.y / area.y);
            offset.z -= area.z * Mathf.Round(offset.z / area.z);
            return offset;
        }

        /// <summary>Air flows around a moving body: forward in front of it and behind it, and backward past its sides.</summary>
        private Vector3 Stir(Vector3 velocity, Vector3 fromBody, Vector3 move)
        {
            fromBody.y *= 0.6f; // The body is taller than it is wide.
            float gap = fromBody.magnitude;
            float speed = move.magnitude;
            if (gap >= reach || speed < 0.5f)
            {
                return velocity;
            }

            float near = 1f - gap / reach;
            Vector3 away = fromBody / Mathf.Max(gap, 0.01f);
            Vector3 flow = (2f * Vector3.Dot(move, away) * away - move) * strength + Vector3.up * (speed * lift);
            return Vector3.Lerp(velocity, flow * near, 1f - Mathf.Exp(-Grip * near * Time.deltaTime));
        }

        private Vector3 Gust(Vector3 position)
        {
            if (gustSpeed <= 0f)
            {
                return Vector3.zero;
            }

            Vector3 away = position - gustOrigin;
            float near = 1f - away.magnitude / gustReach;
            return near > 0f ? away.normalized * (gustSpeed * near) : Vector3.zero;
        }
    }
}
