using Raidou.Enemies;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// Finds what the player aims at with the mouse, the arrow keys or the right stick.
    /// Only the head and the flashlight follow it. The body turns when the player walks.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(PlayerInput))]
    public class PlayerAim : MonoBehaviour
    {
        private const float EyeHeight = 3.6f;
        private const float LightHeight = 2.2f;
        private const float FarAway = 200f;
        private const float LeastPull = 4f;
        private const float LeastPointing = 25f;
        private const int PlayerLayer = 3;
        private const int SolidLayers = Physics.DefaultRaycastLayers & ~(1 << PlayerLayer);

        [Tooltip("How close to an enemy the mouse has to be for the light to aim straight at it.")]
        [SerializeField] private float enemyRadius = 2f;
        [Tooltip("How much the eyes turn from the mouse toward the camera, so the face stays visible.")]
        [Range(0f, 1f)]
        [SerializeField] private float towardCamera = 0.3f;
        [Tooltip("A slanting beam is brightest on its near side. Aiming this many degrees farther brings the bright middle back to the mouse.")]
        [SerializeField] private float overshoot = 4f;

        private readonly RaycastHit[] hits = new RaycastHit[64];

        private PlayerInput input;
        private Camera view;

        /// <summary>False until the player aims somewhere. Then the head and the light simply point ahead.</summary>
        public bool IsAiming { get; private set; }
        /// <summary>The spot in the room that the flashlight should shine on.</summary>
        public Vector3 LightTarget { get; private set; }
        /// <summary>The spot the eyes should look at. On the screen it is where the mouse is, level with the player.</summary>
        public Vector3 LookTarget { get; private set; }

        private void Awake()
        {
            input = GetComponent<PlayerInput>();
            view = Camera.main;
        }

        private void Update()
        {
            IsAiming = input.IsLooking || input.IsPointing;
            if (input.IsLooking)
            {
                Vector3 ahead = new Vector3(input.Look.x, 0f, input.Look.y).normalized * FarAway;
                LookTarget = transform.position + Vector3.up * EyeHeight + ahead;
                LightTarget = transform.position + Vector3.up * LightHeight + ahead;
            }
            else if (input.IsPointing)
            {
                Ray ray = view.ScreenPointToRay(input.PointerPosition);
                Vector3 beside = BesidePlayer(ray, out float distance);
                float offset = Vector3.Distance(beside, transform.position + Vector3.up * EyeHeight);
                LookTarget = ray.GetPoint(distance - Mathf.Max(LeastPull, offset * towardCamera));
                LightTarget = TryFindEnemy(ray, out Vector3 found) || TryFindSurface(ray, distance, out found) ? found : beside;
            }
        }

        /// <summary>
        /// Whether the player looks at a spot. With the mouse this counts on the screen: the pointer has to lie in its direction, seen from the player's head.
        /// Walls are not checked.
        /// </summary>
        public bool IsLookingAt(Vector3 spot, float withinAngle)
        {
            Vector3 eyes = transform.position + Vector3.up * EyeHeight;
            Vector3 toSpot = Vector3.ProjectOnPlane(spot - eyes, Vector3.up);
            if (input.IsLooking)
            {
                return Vector3.Angle(new Vector3(input.Look.x, 0f, input.Look.y), toSpot) <= withinAngle;
            }

            Vector2 head = view.WorldToScreenPoint(eyes);
            Vector2 toPointer = (Vector2)input.PointerPosition - head;
            if (!input.IsPointing || toPointer.magnitude < LeastPointing)
            {
                return Vector3.Angle(transform.forward, toSpot) <= withinAngle;
            }

            Vector2 onScreen = (Vector2)view.WorldToScreenPoint(spot) - head;
            return Vector2.Angle(toPointer, onScreen) <= withinAngle;
        }

        /// <summary>Where the mouse is if the screen stood right at the player.</summary>
        private Vector3 BesidePlayer(Ray ray, out float distance)
        {
            Plane screen = new Plane(view.transform.forward, transform.position + Vector3.up * EyeHeight);
            screen.Raycast(ray, out distance);
            return ray.GetPoint(distance);
        }

        private bool TryFindEnemy(Ray ray, out Vector3 position)
        {
            float nearest = float.MaxValue;
            position = default;

            int count = Physics.SphereCastNonAlloc(ray, enemyRadius, hits, view.farClipPlane, SolidLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Vector3 center = hits[i].collider.bounds.center;
                float offset = Vector3.Cross(ray.direction, center - ray.origin).magnitude;
                if (offset < nearest && hits[i].collider.TryGetComponent(out EnemyAI _))
                {
                    nearest = offset;
                    position = center;
                }
            }

            return nearest < float.MaxValue;
        }

        private bool TryFindSurface(Ray ray, float playerDistance, out Vector3 position)
        {
            float nearest = float.MaxValue;
            position = default;

            int count = Physics.RaycastNonAlloc(ray, hits, view.farClipPlane, SolidLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                // Pillars and pipes between the camera and the player must not turn the light toward the camera.
                bool isInTheWay = hits[i].distance < playerDistance && hits[i].point.y > transform.position.y + LightHeight;
                if (hits[i].distance < nearest && !isInTheWay)
                {
                    nearest = hits[i].distance;
                    position = AimPast(hits[i]);
                }
            }

            return nearest < float.MaxValue;
        }

        private Vector3 AimPast(RaycastHit hit)
        {
            Vector3 light = transform.position + Vector3.up * LightHeight;
            Vector3 beam = hit.point - light;
            Vector3 alongSurface = Vector3.ProjectOnPlane(beam, hit.normal);
            float slant = alongSurface.magnitude / beam.magnitude;
            return light + Vector3.RotateTowards(beam, alongSurface, overshoot * slant * Mathf.Deg2Rad, 0f);
        }
    }
}
