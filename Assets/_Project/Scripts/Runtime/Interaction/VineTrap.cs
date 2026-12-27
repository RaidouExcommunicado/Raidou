using Raidou.Core;
using Raidou.Player;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>
    /// Vines on the floor that grab whoever steps on them. Every wiggle loosens them, but it is loud, and they tighten again during a pause.
    /// Once the player is free they shrivel up for a while and then grow back. Jumping over them is safe.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class VineTrap : MonoBehaviour
    {
        private const float FullWeight = 100f;
        private const float LoosestGrip = 0.6f;
        private const float StepOffTime = 0.5f;
        private const float TugAngle = 9f;
        private const float TugFade = 9f;

        private enum State { Waiting, Holding, Withered }

        [Header("Struggle")]
        [Tooltip("How many wiggles it takes to break free.")]
        [SerializeField] private int wiggles = 14;
        [Tooltip("How long the player can pause before the vines tighten again, in seconds.")]
        [SerializeField] private float pauseTime = 0.4f;
        [Tooltip("How many wiggles are lost per second of pausing.")]
        [SerializeField] private float tightenSpeed = 5f;
        [Tooltip("How far enemies hear a wiggle.")]
        [SerializeField] private float noiseRadius = 30f;
        [Tooltip("How long the vines stay shrivelled after the player broke free, in seconds.")]
        [SerializeField] private float regrowTime = 8f;

        [Header("Look")]
        [Tooltip("Needs the blend shapes Grab, Wither and Stir.")]
        [SerializeField] private SkinnedMeshRenderer vines;
        [Tooltip("They start to stir when the player comes this close.")]
        [SerializeField] private float stirDistance = 12f;
        [SerializeField] private float stirSpeed = 2.2f;
        [Tooltip("How long it takes to grab, in seconds.")]
        [SerializeField] private float grabTime = 0.2f;
        [Tooltip("How long it takes to shrivel up or grow back, in seconds.")]
        [SerializeField] private float witherTime = 0.7f;

        [Header("Sounds")]
        [SerializeField] private AudioClip grabSound;
        [SerializeField] private AudioClip wiggleSound;
        [SerializeField] private AudioClip snapSound;

        private Transform player;
        private State state;
        private Vector2 tug;
        private float loosened;
        private float lastWiggle;
        private float lastTouched;
        private float regrowAt;
        private float grab;
        private float wither;
        private int grabShape;
        private int witherShape;
        private int stirShape;

        private void Awake()
        {
            grabShape = vines.sharedMesh.GetBlendShapeIndex("Grab");
            witherShape = vines.sharedMesh.GetBlendShapeIndex("Wither");
            stirShape = vines.sharedMesh.GetBlendShapeIndex("Stir");
        }

        private void Start()
        {
            player = GameObject.FindGameObjectWithTag(GameTags.Player).transform;
        }

        private void OnTriggerStay(Collider other)
        {
            if (!enabled || !other.TryGetComponent(out PlayerSnare snare))
            {
                return;
            }

            lastTouched = Time.time;
            if (state == State.Waiting && snare.TryCatch(this))
            {
                Hold();
            }
        }

        private void Update()
        {
            if (state == State.Holding && Time.time > lastWiggle + pauseTime)
            {
                loosened = Mathf.MoveTowards(loosened, 0f, tightenSpeed * Time.deltaTime);
            }
            else if (state == State.Withered && Time.time > regrowAt && Time.time > lastTouched + StepOffTime)
            {
                state = State.Waiting;
            }

            if (vines.isVisible)
            {
                Animate();
            }
        }

        /// <summary>The player pulls once. Returns true when that sets them free.</summary>
        public bool Loosen(Vector2 direction)
        {
            loosened++;
            lastWiggle = Time.time;
            tug = direction;
            Noise.Make(transform.position, noiseRadius);

            bool isFree = loosened >= wiggles;
            if (isFree)
            {
                state = State.Withered;
                regrowAt = Time.time + regrowTime;
                Sound.Play(snapSound, transform.position);
                DustPuffs.Kick(transform.position, 0.4f);
                CameraShake.Shake(0.3f);
            }
            else
            {
                Sound.Play(wiggleSound, transform.position, 0.7f, Random.Range(0.85f, 1.1f) + 0.25f * loosened / wiggles);
                DustPuffs.Kick(transform.position, 0.1f);
            }

            return isFree;
        }

        private void Hold()
        {
            state = State.Holding;
            loosened = 0f;
            lastWiggle = Time.time;
            Sound.Play(grabSound, transform.position);
            DustPuffs.Kick(transform.position, 0.35f);
            CameraShake.Shake(0.4f);
        }

        private void Animate()
        {
            float wantedGrab = state == State.Holding ? Mathf.Lerp(1f, LoosestGrip, loosened / wiggles) : 0f;
            grab = Mathf.MoveTowards(grab, wantedGrab, Time.deltaTime / grabTime);
            wither = Mathf.MoveTowards(wither, state == State.Withered ? 1f : 0f, Time.deltaTime / witherTime);

            float closeness = 1f - Mathf.Clamp01(Vector3.Distance(player.position, transform.position) / stirDistance);
            float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * stirSpeed * (1f + closeness) + transform.position.x);
            float stir = wave * Mathf.Lerp(0.25f, 1f, closeness) * (1f - Mathf.Max(grab, wither));

            vines.SetBlendShapeWeight(grabShape, grab * FullWeight);
            vines.SetBlendShapeWeight(witherShape, wither * FullWeight);
            vines.SetBlendShapeWeight(stirShape, stir * FullWeight);

            tug = Vector2.Lerp(tug, Vector2.zero, 1f - Mathf.Exp(-TugFade * Time.deltaTime));
            Quaternion tilt = Quaternion.Euler(tug.y * TugAngle, 0f, -tug.x * TugAngle);
            vines.transform.localRotation = Quaternion.Inverse(transform.rotation) * tilt * transform.rotation;
        }
    }
}
