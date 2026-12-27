using Raidou.Core;
using Raidou.Items;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// A handheld light the player takes out of the bag. It shines on whatever the player aims at, see <see cref="PlayerAim"/>.
    /// It is put away while both hands are busy, and comes back on afterwards. Its battery runs down while it shines,
    /// and now and then it cuts out, see <see cref="FlashlightFault"/>.
    /// </summary>
    [RequireComponent(typeof(Inventory), typeof(PlayerAim), typeof(FlashlightFault))]
    public class Flashlight : MonoBehaviour, IItemUser
    {
        private const float FullCharge = 0.99f;
        private const float FlickerSpeed = 5f;
        private const float MinTargetDistance = 1.5f;
        private const float MaxTilt = 75f;
        private static readonly int StrengthId = Shader.PropertyToID("_Strength");
        private static readonly int GlowId = Shader.PropertyToID("_EmissionColor");

        [Tooltip("The flashlight model. Its forward axis is the direction of the beam.")]
        [SerializeField] private GameObject model;
        [SerializeField] private Light beam;
        [Tooltip("The bone that holds the flashlight.")]
        [SerializeField] private Transform hand;
        [Tooltip("How quickly the light swings toward what the player aims at.")]
        [SerializeField] private float aimSpeed = 16f;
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
        [Tooltip("The glass at the front, which glows while the light is on.")]
        [SerializeField] private Renderer lens;
        [SerializeField] private AudioClip switchSound;
        [SerializeField] private AudioClip deadSound;

        private PlayerInput input;
        private PlayerAim aim;
        private PlayerController player;
        private PlayerHands hands;
        private Inventory inventory;
        private FlashlightFault fault;
        private MaterialPropertyBlock beamLook;
        private MaterialPropertyBlock lensLook;
        private Vector2 heading;
        private float fullIntensity;
        private bool isSwitchedOn;

        /// <summary>True while the player holds it switched on, even if it has just cut out.</summary>
        public bool IsInHand => isSwitchedOn && !player.IsHanging && !hands.IsHolding;
        public bool IsShining => IsInHand && !fault.IsDark;
        /// <summary>Where the light points, whichever way the body faces.</summary>
        public Vector3 Direction => Quaternion.Euler(-heading.y, heading.x, 0f) * Vector3.forward;

        private void Awake()
        {
            input = GetComponent<PlayerInput>();
            aim = GetComponent<PlayerAim>();
            player = GetComponent<PlayerController>();
            hands = GetComponent<PlayerHands>();
            inventory = GetComponent<Inventory>();
            fault = GetComponent<FlashlightFault>();
            beamLook = new MaterialPropertyBlock();
            lensLook = new MaterialPropertyBlock();
            fullIntensity = beam.intensity;
            heading = HeadingOf(transform.forward);
            model.SetActive(false);
        }

        private void Update()
        {
            if (input.FlashlightPressed)
            {
                PutAway();
            }

            fault.Tick(IsShining);
            if (IsShining)
            {
                DrainBattery();
            }

            Aim();
        }

        private void LateUpdate()
        {
            // The hand is only in its final place after the animator has run.
            model.SetActive(IsInHand);
            model.transform.SetPositionAndRotation(hand.position, Quaternion.LookRotation(Direction));
            beam.enabled = visibleBeam.enabled = IsShining;
            if (!IsShining)
            {
                ShowGlow(0f);
            }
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
            float brightness = Mathf.Lerp(1f, faintest, weakness) * (1f - waver) * fault.Brightness;

            beam.intensity = fullIntensity * brightness;
            beamLook.SetFloat(StrengthId, visibleBeam.sharedMaterial.GetFloat(StrengthId) * brightness);
            visibleBeam.SetPropertyBlock(beamLook);
            ShowGlow(brightness);
        }

        private void ShowGlow(float brightness)
        {
            lensLook.SetColor(GlowId, lens.sharedMaterial.GetColor(GlowId) * brightness);
            lens.SetPropertyBlock(lensLook);
        }

        /// <summary>Swings the light toward the target. Without one it points where the body faces.</summary>
        private void Aim()
        {
            Vector3 toTarget = aim.IsAiming ? aim.LightTarget - model.transform.position : transform.forward * MinTargetDistance;
            if (toTarget.magnitude < MinTargetDistance)
            {
                return; // So close there is no telling which way, so keep the last direction.
            }

            Vector2 wanted = HeadingOf(toTarget);
            float ease = 1f - Mathf.Exp(-aimSpeed * Time.deltaTime);
            heading.x = Mathf.LerpAngle(heading.x, wanted.x, ease);
            heading.y = Mathf.Lerp(heading.y, Mathf.Clamp(wanted.y, -MaxTilt, MaxTilt), ease);
        }

        /// <summary>How far around and how far up a direction is, in degrees.</summary>
        private static Vector2 HeadingOf(Vector3 direction)
        {
            float level = new Vector2(direction.x, direction.z).magnitude;
            return new Vector2(Mathf.Atan2(direction.x, direction.z), Mathf.Atan2(direction.y, level)) * Mathf.Rad2Deg;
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
