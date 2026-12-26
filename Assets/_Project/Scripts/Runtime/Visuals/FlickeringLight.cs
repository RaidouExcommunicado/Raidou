using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>
    /// A failing lamp: it hums slightly and dips now and then.
    /// Dips are soft and spaced out, to stay easy on players who are sensitive to flashing.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public class FlickeringLight : MonoBehaviour
    {
        private const float MinTimeBetweenDips = 0.45f;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");

        [Tooltip("Average time between dips, in seconds.")]
        [SerializeField] private float dipInterval = 4f;
        [Tooltip("How dark a dip gets. 0 is fully off.")]
        [Range(0f, 1f)]
        [SerializeField] private float dipBrightness = 0.25f;
        [Range(0f, 0.3f)]
        [SerializeField] private float hum = 0.06f;
        [Tooltip("The glowing part of the lamp, dimmed together with the light.")]
        [SerializeField] private Renderer bulb;
        [Tooltip("The visible cone of light, dimmed together with the light.")]
        [SerializeField] private Renderer beam;

        private Light lamp;
        private MaterialPropertyBlock block;
        private float fullIntensity;
        private float seed;
        private float level = 1f;
        private float target = 1f;
        private float nextChange;

        private void Awake()
        {
            lamp = GetComponent<Light>();
            block = new MaterialPropertyBlock();
            fullIntensity = lamp.intensity;
            seed = Random.value * 100f;
            nextChange = Time.time + Random.value * dipInterval;
        }

        private void Update()
        {
            if (Time.time >= nextChange)
            {
                bool isDipping = target < 1f;
                target = isDipping ? 1f : dipBrightness;
                nextChange = Time.time + (isDipping ? MinTimeBetweenDips + Random.value * dipInterval * 2f : Random.Range(0.06f, 0.3f));
            }

            level = Mathf.MoveTowards(level, target, Time.deltaTime * 9f);
            float brightness = level * (1f - hum * Mathf.PerlinNoise(Time.time * 7f, seed));

            lamp.intensity = fullIntensity * brightness;
            Dim(bulb, EmissionColorId, brightness);
            Dim(beam, StrengthId, brightness);
        }

        private void Dim(Renderer part, int property, float brightness)
        {
            if (part == null)
            {
                return;
            }

            if (property == EmissionColorId)
            {
                block.SetColor(property, part.sharedMaterial.GetColor(property) * brightness);
            }
            else
            {
                block.SetFloat(property, part.sharedMaterial.GetFloat(property) * brightness);
            }

            part.SetPropertyBlock(block);
            block.Clear();
        }
    }
}
