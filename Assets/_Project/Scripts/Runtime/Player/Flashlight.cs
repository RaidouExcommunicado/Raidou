using Raidou.Core;
using Raidou.Enemies;
using Raidou.Items;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// A handheld light the player takes out of the bag and aims, either toward the mouse or with the arrow keys or right stick.
    /// It is put away while both hands are busy, and comes back on afterwards. Its battery runs down while it shines.
    /// </summary>
    [RequireComponent(typeof(Inventory))]
    public class Flashlight : MonoBehaviour, IItemUser
    {
        private const float FullCharge = 0.99f;
        private const float FlickerSpeed = 5f;
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");

        private const float HoldHeight = 3f;
        private const float MinPointerDistance = 1.5f;

        [Tooltip("The flashlight model. Its forward axis is the direction of the beam.")]
        [SerializeField] private GameObject model;
        [SerializeField] private Light beam;
        [Tooltip("The bone that holds the flashlight.")]
        [SerializeField] private Transform hand;
        [Tooltip("How far the beam tilts up, in degrees.")]
        [SerializeField] private float upwardTilt = 0f;
        [Tooltip("Layers that stop the light from reaching something.")]
        [SerializeField] private LayerMask blockingMask = (1 << 6) | (1 << 7) | (1 << 8) | (1 << 9);
        [Tooltip("Share of the light's range that is bright enough for enemies to notice.")]
        [Range(0f, 1f)]
        [SerializeField] private float effectiveRange = 0.85f;

        [Header("Battery")]
        [SerializeField] private InventoryItemData flashlightItem;
        [SerializeField] private InventoryItemData batteryItem;
        [Tooltip("How long a full battery shines, in seconds.")]
        [SerializeField] private float batteryLife = 180f;
        [Tooltip("Share of the battery at which the light starts to fade and waver.")]
        [Range(0f, 1f)]
        [SerializeField] private float lowCharge = 0.15f;
        [Tooltip("How bright the light still is just before the battery is dead.")]
        [Range(0f, 1f)]
        [SerializeField] private float faintest = 0.35f;
        [Tooltip("The visible cone of light, which fades together with the light.")]
        [SerializeField] private Renderer visibleBeam;
        [SerializeField] private AudioClip switchSound;
        [SerializeField] private AudioClip deadSound;

        private readonly RaycastHit[] pointedAt = new RaycastHit[32];

        private PlayerInput input;
        private PlayerClimbing climbing;
        private PlayerHands hands;
        private Inventory inventory;
        private MaterialPropertyBlock beamLook;
        private Camera view;
        private Vector3 pointerDirection;
        private float fullIntensity;
        private bool isSwitchedOn;

        public bool IsShining => isSwitchedOn && !climbing.IsActive && !hands.IsHolding;
        /// <summary>True while the player points the light somewhere instead of just carrying it.</summary>
        public bool IsAiming => IsShining && (input.IsLooking || (IsFollowingMouse && !input.RunHeld && !input.GrabHeld));
        /// <summary>True while the mouse points the light. Running and grabbing turn the player back to where they are going.</summary>
        public bool IsFollowingMouse => IsShining && input.IsPointing;
        public Vector3 AimDirection => input.IsLooking ? new Vector3(input.Look.x, 0f, input.Look.y).normalized : pointerDirection;

        private void Awake()
        {
            input = GetComponent<PlayerInput>();
            climbing = GetComponent<PlayerClimbing>();
            hands = GetComponent<PlayerHands>();
            inventory = GetComponent<Inventory>();
            beamLook = new MaterialPropertyBlock();
            fullIntensity = beam.intensity;
            view = Camera.main;
            pointerDirection = transform.forward;
            model.SetActive(false);
        }

        private void Update()
        {
            if (input.FlashlightPressed)
            {
                PutAway();
            }

            if (IsShining)
            {
                DrainBattery();
            }

            if (input.IsPointing)
            {
                AimAtPointer();
            }
        }

        private void LateUpdate()
        {
            // The hand is only in its final place after the animator has run.
            model.SetActive(IsShining);
            Quaternion direction = transform.rotation * Quaternion.Euler(-upwardTilt, 0f, 0f);
            model.transform.SetPositionAndRotation(hand.position, direction);
        }

        /// <summary>Checks whether the beam falls on any part of an object of this size.</summary>
        public bool Illuminates(Bounds target)
        {
            if (!IsShining)
            {
                return false;
            }

            Vector3 up = Vector3.up * target.extents.y * 0.7f;
            Vector3 side = beam.transform.right * target.extents.x * 0.6f;
            return Reaches(target.center) || Reaches(target.center + up) || Reaches(target.center - up)
                || Reaches(target.center + side) || Reaches(target.center - side);
        }

        public string DescribeUse(InventoryItem item)
        {
            if (item.Data == flashlightItem)
            {
                return isSwitchedOn ? "Switch off" : "Switch on";
            }

            return item.Data == batteryItem ? "Reload flashlight" : null;
        }

        public bool IsInUse(InventoryItem item)
        {
            return isSwitchedOn && item.Data == flashlightItem;
        }

        public bool TryUse(InventoryItem item, out string message)
        {
            return item.Data == batteryItem ? TryReload(item, out message) : TrySwitch(item, out message);
        }

        private bool TrySwitch(InventoryItem flashlight, out string message)
        {
            if (!isSwitchedOn && flashlight.Charge <= 0f)
            {
                message = "The battery is dead";
                return false;
            }

            isSwitchedOn = !isSwitchedOn;
            Sound.Play(switchSound, transform.position);
            message = null;
            return true;
        }

        private bool TryReload(InventoryItem battery, out string message)
        {
            InventoryItem flashlight = inventory.Grid.Find(flashlightItem);
            if (flashlight == null || flashlight.Charge > FullCharge)
            {
                message = flashlight == null ? "There is no flashlight to put it in" : "The flashlight is still full";
                return false;
            }

            flashlight.Charge = 1f;
            inventory.Grid.Remove(battery);
            message = "The flashlight is full again";
            return true;
        }

        /// <summary>A quick way to hide the light. Taking it out again goes through the bag.</summary>
        private void PutAway()
        {
            if (isSwitchedOn)
            {
                isSwitchedOn = false;
                Sound.Play(switchSound, transform.position);
            }
            else
            {
                inventory.Notify("The flashlight is in the bag");
            }
        }

        private void DrainBattery()
        {
            InventoryItem flashlight = inventory.Grid.Find(flashlightItem);
            float before = flashlight.Charge;
            flashlight.Charge = Mathf.Max(0f, before - Time.deltaTime / batteryLife);
            ShowCharge(flashlight.Charge);

            if (before > lowCharge && flashlight.Charge <= lowCharge)
            {
                inventory.Notify("The flashlight is getting weak");
            }

            if (flashlight.Charge <= 0f)
            {
                isSwitchedOn = false;
                Sound.Play(deadSound, transform.position);
                inventory.Notify("The battery is dead");
            }
        }

        /// <summary>The light fades and wavers slowly at the end. It never flashes, to stay easy on sensitive players.</summary>
        private void ShowCharge(float charge)
        {
            float weakness = 1f - Mathf.Clamp01(charge / lowCharge);
            float waver = Mathf.PerlinNoise(Time.time * FlickerSpeed, 0f) * 0.4f * weakness;
            float brightness = Mathf.Lerp(1f, faintest, weakness) * (1f - waver);

            beam.intensity = fullIntensity * brightness;
            beamLook.SetFloat(StrengthId, visibleBeam.sharedMaterial.GetFloat(StrengthId) * brightness);
            visibleBeam.SetPropertyBlock(beamLook);
        }

        private void AimAtPointer()
        {
            Ray ray = view.ScreenPointToRay(input.PointerPosition);
            Vector3 aim = TryFindEnemy(ray, out Vector3 enemy) ? enemy - transform.position : FromPlayerToPointer(ray);
            aim.y = 0f;

            // On top of the player there is no telling which way, so keep the last direction.
            if (aim.magnitude > MinPointerDistance)
            {
                pointerDirection = aim.normalized;
            }
        }

        /// <summary>Right of the player on the screen is right, and above the player is away from the camera, like the arrow keys.</summary>
        private Vector3 FromPlayerToPointer(Ray ray)
        {
            Vector3 light = transform.position + Vector3.up * HoldHeight;
            Plane screenThroughPlayer = new Plane(view.transform.forward, light);
            screenThroughPlayer.Raycast(ray, out float distance);
            Vector3 offset = view.transform.InverseTransformVector(ray.GetPoint(distance) - light);
            return new Vector3(offset.x, 0f, offset.y);
        }

        private bool TryFindEnemy(Ray ray, out Vector3 position)
        {
            int count = Physics.RaycastNonAlloc(ray, pointedAt, view.farClipPlane, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (pointedAt[i].collider.TryGetComponent(out EnemyAI enemy))
                {
                    position = enemy.transform.position;
                    return true;
                }
            }

            position = default;
            return false;
        }

        private bool Reaches(Vector3 point)
        {
            Vector3 origin = beam.transform.position;
            Vector3 toPoint = point - origin;

            return toPoint.magnitude <= beam.range * effectiveRange
                && Vector3.Angle(beam.transform.forward, toPoint) <= beam.spotAngle * 0.5f
                && !Physics.Linecast(origin, point, blockingMask, QueryTriggerInteraction.Ignore);
        }
    }
}
