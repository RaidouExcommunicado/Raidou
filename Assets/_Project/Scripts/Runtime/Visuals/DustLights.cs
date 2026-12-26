using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>Tells the Lit Dust shader where the nearest lamps are, so dust shows up in their light and in the flashlight beam.</summary>
    [DefaultExecutionOrder(100)] // After the flashlight has moved to the hand.
    public class DustLights : MonoBehaviour
    {
        private const int MaxLamps = 24; // The same number as in LitDust.shader.

        private static readonly int CountId = Shader.PropertyToID("_DustLampCount");
        private static readonly int PositionId = Shader.PropertyToID("_DustLampPosition");
        private static readonly int ColorId = Shader.PropertyToID("_DustLampColor");
        private static readonly int DirectionId = Shader.PropertyToID("_DustLampDirection");

        [Tooltip("How far in front of the camera the room is.")]
        [SerializeField] private float distance = 60f;
        [Tooltip("Lamps whose light ends farther than this from the room are left out.")]
        [SerializeField] private float reach = 70f;

        private readonly Light[] nearest = new Light[MaxLamps];
        private readonly float[] gaps = new float[MaxLamps];
        private readonly Vector4[] positions = new Vector4[MaxLamps];
        private readonly Vector4[] colors = new Vector4[MaxLamps];
        private readonly Vector4[] directions = new Vector4[MaxLamps];

        private Light[] lamps;
        private int count;

        private void Start()
        {
            lamps = FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        }

        private void LateUpdate()
        {
            FindNearest(transform.position + transform.forward * distance);
            for (int i = 0; i < count; i++)
            {
                Describe(nearest[i], i);
            }

            Shader.SetGlobalInteger(CountId, count);
            Shader.SetGlobalVectorArray(PositionId, positions);
            Shader.SetGlobalVectorArray(ColorId, colors);
            Shader.SetGlobalVectorArray(DirectionId, directions);
        }

        private void OnDisable()
        {
            Shader.SetGlobalInteger(CountId, 0);
        }

        private void FindNearest(Vector3 center)
        {
            count = 0;
            foreach (Light lamp in lamps)
            {
                if (lamp == null || !lamp.isActiveAndEnabled || lamp.type == LightType.Directional)
                {
                    continue;
                }

                float gap = Vector3.Distance(lamp.transform.position, center) - lamp.range;
                if (gap < reach && (count < MaxLamps || gap < gaps[count - 1]))
                {
                    Insert(lamp, gap);
                }
            }
        }

        /// <summary>Keeps the list sorted, nearest first. The farthest lamp drops out when the list is full.</summary>
        private void Insert(Light lamp, float gap)
        {
            int i = Mathf.Min(count, MaxLamps - 1);
            for (; i > 0 && gaps[i - 1] > gap; i--)
            {
                gaps[i] = gaps[i - 1];
                nearest[i] = nearest[i - 1];
            }

            gaps[i] = gap;
            nearest[i] = lamp;
            count = Mathf.Min(count + 1, MaxLamps);
        }

        private void Describe(Light lamp, int i)
        {
            // A point light shines everywhere: no cone, always 1.
            float coneScale = 0f;
            float coneOffset = 1f;
            if (lamp.type == LightType.Spot)
            {
                float edge = Mathf.Cos(lamp.spotAngle * 0.5f * Mathf.Deg2Rad);
                coneScale = 1f / Mathf.Max(0.01f, (1f - edge) * 0.8f);
                coneOffset = -edge * coneScale;
            }

            Transform place = lamp.transform;
            Vector3 position = place.position;
            Vector3 direction = place.forward;
            Color color = lamp.color * lamp.intensity;
            positions[i] = new Vector4(position.x, position.y, position.z, 1f / (lamp.range * lamp.range));
            colors[i] = new Vector4(color.r, color.g, color.b, coneOffset);
            directions[i] = new Vector4(direction.x, direction.y, direction.z, coneScale);
        }
    }
}
