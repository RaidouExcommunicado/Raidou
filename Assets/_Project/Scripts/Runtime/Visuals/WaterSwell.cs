using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>
    /// A patch of water that swells, ripples and splashes over something that moves below it.
    /// It lies on the flat water, uses the same material and fades into it at the edge.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class WaterSwell : MonoBehaviour
    {
        private const int Rings = 30;
        private const int Spokes = 48;
        private const float Lift = 0.03f;
        private const float Smoothing = 5f;
        private const float RippleLength = 3.4f;
        private const float RippleSpeed = 7f;
        private const float SplashSpeed = 11f;
        private const float SplashWidth = 1.6f;
        private const float SplashTime = 1.6f;

        [SerializeField] private float radius = 15f;
        [Tooltip("How high the water rises at most before something breaks through.")]
        [SerializeField] private float swellHeight = 3.4f;
        [SerializeField] private float swellWidth = 3.8f;
        [SerializeField] private float rippleHeight = 0.34f;
        [SerializeField] private float splashHeight = 1.5f;
        [Tooltip("Thrown up when something breaks through or falls back in.")]
        [SerializeField] private ParticleSystem drops;
        [Tooltip("Rises while the water swells.")]
        [SerializeField] private ParticleSystem bubbles;

        private MeshRenderer view;
        private Mesh mesh;
        private Vector3[] points;
        private Vector3[] normals;
        private float swell;
        private float ripple;
        private float splashAge = SplashTime;
        private float splashStrength;

        /// <summary>How far the water bulges, from 0 to 1.</summary>
        public float Swell { get; set; }
        /// <summary>How restless the water is, from 0 to 1.</summary>
        public float Ripple { get; set; }
        /// <summary>The height of the still water.</summary>
        public float Surface => transform.position.y;

        private void Awake()
        {
            view = GetComponent<MeshRenderer>();
            BuildMesh();
            view.enabled = false;
        }

        private void OnDestroy()
        {
            Destroy(mesh);
        }

        private void Update()
        {
            float blend = 1f - Mathf.Exp(-Smoothing * Time.deltaTime);
            swell = Mathf.Lerp(swell, Swell, blend);
            ripple = Mathf.Lerp(ripple, Ripple, blend);
            splashAge += Time.deltaTime;

            view.enabled = swell > 0.01f || ripple > 0.01f || splashAge < SplashTime;
            if (view.enabled)
            {
                Shape();
            }

            ParticleSystem.EmissionModule emission = bubbles.emission;
            emission.rateOverTime = Swell * 60f;
        }

        public void MoveTo(Vector3 point)
        {
            transform.position = new Vector3(point.x, transform.position.y, point.z);
        }

        /// <summary>Throws up drops and sends a wave outward.</summary>
        /// <param name="strength">1 for something huge.</param>
        public void Splash(float strength)
        {
            splashAge = 0f;
            splashStrength = strength;
            swell = 0f;
            drops.Emit(Mathf.RoundToInt(70f * strength));
        }

        private void BuildMesh()
        {
            points = new Vector3[Rings * Spokes + 1];
            normals = new Vector3[points.Length];
            int[] corners = new int[(Rings * 2 - 1) * Spokes * 3];
            int next = 0;
            for (int ring = 0; ring < Rings; ring++)
            {
                for (int spoke = 0; spoke < Spokes; spoke++)
                {
                    int here = ring * Spokes + spoke + 1;
                    int beside = ring * Spokes + (spoke + 1) % Spokes + 1;
                    int inside = ring == 0 ? 0 : here - Spokes;
                    corners[next++] = inside;
                    corners[next++] = beside;
                    corners[next++] = here;
                    if (ring > 0)
                    {
                        corners[next++] = inside;
                        corners[next++] = beside - Spokes;
                        corners[next++] = beside;
                    }
                }
            }

            mesh = new Mesh { name = "Water Swell" };
            mesh.MarkDynamic();
            Shape();
            mesh.triangles = corners;
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(radius * 2f, swellHeight * 4f, radius * 2f));
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        private void Shape()
        {
            points[0] = Vector3.up * HeightAt(0f, 0f);
            normals[0] = Vector3.up;
            for (int ring = 0; ring < Rings; ring++)
            {
                float distance = radius * (ring + 1) / Rings;
                for (int spoke = 0; spoke < Spokes; spoke++)
                {
                    float angle = spoke * Mathf.PI * 2f / Spokes;
                    Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    float height = HeightAt(distance, angle);
                    float slope = (HeightAt(distance + 0.1f, angle) - height) / 0.1f;

                    int index = ring * Spokes + spoke + 1;
                    points[index] = outward * distance + Vector3.up * height;
                    normals[index] = (Vector3.up - outward * slope).normalized;
                }
            }

            mesh.SetVertices(points);
            mesh.SetNormals(normals);
        }

        private float HeightAt(float distance, float angle)
        {
            float lumps = 1f + 0.12f * Mathf.Sin(angle * 3f + Time.time * 2.3f) + 0.07f * Mathf.Sin(angle * 5f - Time.time * 3.1f);
            float width = swellWidth * lumps;
            float height = swell * swellHeight * Mathf.Exp(-distance * distance / (width * width));

            float wave = Mathf.Sin(distance * Mathf.PI * 2f / RippleLength - Time.time * RippleSpeed);
            height += ripple * rippleHeight * wave * Mathf.Exp(-distance * 0.16f);

            if (splashAge < SplashTime)
            {
                float behind = (distance - splashAge * SplashSpeed) / SplashWidth;
                height += splashStrength * splashHeight * (1f - splashAge / SplashTime) * lumps * Mathf.Exp(-behind * behind);
            }

            float edge = Mathf.InverseLerp(1f, 0.7f, distance / radius);
            return Lift + height * edge * edge;
        }
    }
}
