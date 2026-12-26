using System;
using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>
    /// Moves a creature's bones in code: the feet step with the ground, and the hands, head and jaw follow what the creature is doing.
    /// </summary>
    public class CreatureRig : MonoBehaviour
    {
        private const float MovingSpeed = 1.5f;
        private const float SpeedSmoothing = 10f;
        private const float PoseSmoothing = 9f;

        [Serializable]
        private class Limb
        {
            public Transform upper;
            public Transform lower;
            public Transform end;
            [Tooltip("The way the knee or elbow bends, in the creature's own space.")]
            public Vector3 bend = Vector3.forward;

            [NonSerialized] public Vector3 RestEnd;
            [NonSerialized] public float UpperLength;
            [NonSerialized] public float LowerLength;
        }

        private struct RestPose
        {
            public Transform Bone;
            public Vector3 Position;
            public Quaternion Rotation;
        }

        [Header("Bones")]
        [SerializeField] private Transform body;
        [SerializeField] private Transform chest;
        [SerializeField] private Transform head;
        [SerializeField] private Transform jaw;
        [SerializeField] private Limb[] legs;
        [SerializeField] private Limb[] arms;

        [Header("Walk")]
        [SerializeField] private float strideLength = 6f;
        [SerializeField] private float stepHeight = 1.2f;
        [SerializeField] private float bob = 0.25f;
        [Tooltip("How far it leans into a run, in degrees.")]
        [SerializeField] private float lean = 14f;
        [SerializeField] private float fullSpeed = 20f;

        [Header("Hands (right side, in the creature's own space)")]
        [SerializeField] private Vector3 handsReaching;
        [SerializeField] private Vector3 handsRaised;
        [SerializeField] private float handSwing = 1f;

        [Header("Head")]
        [SerializeField] private float jawAngle = 40f;
        [Tooltip("Sudden jerks of the head, in degrees.")]
        [SerializeField] private float twitch = 12f;
        [SerializeField] private float maxHeadTurn = 65f;
        [Tooltip("How far it sinks when stunned.")]
        [SerializeField] private float slumpDepth = 1.5f;

        private RestPose[] restPoses;
        private Vector3 lastPosition;
        private Vector3 velocity;
        private float stride;
        private float reach;
        private float raise;
        private float jawOpen;
        private float slump;
        private float seed;

        /// <summary>Hands stretched out in front, from 0 to 1.</summary>
        public float Reach { get; set; }
        /// <summary>Hands lifted to strike, from 0 to 1.</summary>
        public float Raise { get; set; }
        public float JawOpen { get; set; }
        /// <summary>Sunk down and dazed, from 0 to 1.</summary>
        public float Slump { get; set; }
        /// <summary>What the head turns to, or null to look ahead.</summary>
        public Vector3? LookTarget { get; set; }
        /// <summary>Raised each time a foot comes down.</summary>
        public event Action Stepped;

        private void Awake()
        {
            Transform[] bones = body.GetComponentsInChildren<Transform>();
            restPoses = Array.ConvertAll(bones, bone => new RestPose
            {
                Bone = bone,
                Position = bone.localPosition,
                Rotation = bone.localRotation,
            });

            Measure(legs);
            Measure(arms);
            seed = UnityEngine.Random.value * 100f;
            lastPosition = transform.position;
        }

        private void OnEnable()
        {
            lastPosition = transform.position;
            velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f)
            {
                return;
            }

            UpdateMotion(deltaTime);

            foreach (RestPose rest in restPoses)
            {
                rest.Bone.localPosition = rest.Position;
                rest.Bone.localRotation = rest.Rotation;
            }

            float moving = Mathf.Clamp01(velocity.magnitude / MovingSpeed);
            PoseBody(moving);
            PoseLegs(moving);
            PoseArms(moving);
            PoseHead();
        }

        /// <summary>Jumps to a new place without the legs trying to walk there.</summary>
        public void ResetMotion()
        {
            lastPosition = transform.position;
            velocity = Vector3.zero;
        }

        private void Measure(Limb[] limbs)
        {
            foreach (Limb limb in limbs)
            {
                limb.RestEnd = transform.InverseTransformPoint(limb.end.position);
                limb.UpperLength = Vector3.Distance(limb.upper.position, limb.lower.position);
                limb.LowerLength = Vector3.Distance(limb.lower.position, limb.end.position);
            }
        }

        private void UpdateMotion(float deltaTime)
        {
            Vector3 moved = (transform.position - lastPosition) / deltaTime;
            moved.y = 0f;
            lastPosition = transform.position;
            velocity = Vector3.Lerp(velocity, moved, 1f - Mathf.Exp(-SpeedSmoothing * deltaTime));

            float before = stride;
            stride += velocity.magnitude * deltaTime / strideLength;
            if (Mathf.FloorToInt(stride * 2f) != Mathf.FloorToInt(before * 2f))
            {
                Stepped?.Invoke();
            }

            float blend = 1f - Mathf.Exp(-PoseSmoothing * deltaTime);
            reach = Mathf.Lerp(reach, Reach, blend);
            raise = Mathf.Lerp(raise, Raise, blend);
            jawOpen = Mathf.Lerp(jawOpen, JawOpen, blend * 1.5f);
            slump = Mathf.Lerp(slump, Slump, blend * 0.6f);
        }

        private void PoseBody(float moving)
        {
            float step = stride * Mathf.PI * 2f;
            float breath = Mathf.Sin(Time.time * 2.1f + seed);
            float dazed = Mathf.Sin(Time.time * 3.3f) * slump;

            Vector3 offset = Vector3.up * (Mathf.Cos(step * 2f) * bob * moving + breath * bob * 0.25f - slump * slumpDepth);
            offset += Vector3.right * (Mathf.Sin(step) * bob * 0.8f * moving);
            body.position += transform.TransformVector(offset);

            float forwardLean = lean * Mathf.Clamp01(velocity.magnitude / fullSpeed) + slump * 26f;
            RotateAround(body, forwardLean * 0.5f, Mathf.Sin(step) * 5f * moving, dazed * 7f + Mathf.Sin(step) * 2.5f * moving);
            RotateAround(chest, forwardLean * 0.5f + breath * 1.5f, -Mathf.Sin(step) * 8f * moving, dazed * 6f);
        }

        private void PoseLegs(float moving)
        {
            Vector3 heading = transform.InverseTransformDirection(velocity).normalized;

            for (int i = 0; i < legs.Length; i++)
            {
                // Neighbouring legs take turns, so two legs walk and six legs scuttle.
                float phase = Mathf.Repeat(stride + ((i / 2 + i % 2) % 2) * 0.5f, 1f);
                bool isLifted = phase >= 0.5f;
                float along = isLifted ? Mathf.Lerp(-0.25f, 0.25f, (phase - 0.5f) * 2f) : Mathf.Lerp(0.25f, -0.25f, phase * 2f);
                float lift = isLifted ? Mathf.Sin((phase - 0.5f) * 2f * Mathf.PI) : 0f;

                Vector3 foot = legs[i].RestEnd + (heading * (along * strideLength) + Vector3.up * (lift * stepHeight)) * moving;
                Bend(legs[i], transform.TransformPoint(foot));
            }
        }

        private void PoseArms(float moving)
        {
            for (int i = 0; i < arms.Length; i++)
            {
                Limb arm = arms[i];
                float side = arm.RestEnd.x < 0f ? -1f : 1f;
                Vector3 mirror = new Vector3(side, 1f, 1f);
                float swing = Mathf.Sin(stride * Mathf.PI * 2f + (side > 0f ? 0f : Mathf.PI)) * handSwing * moving;

                Vector3 rest = arm.RestEnd + new Vector3(0f, -slump * slumpDepth, swing);
                Vector3 feeler = new Vector3(Wander(i, 1.3f), Wander(i + 5, 1.7f), Wander(i + 9, 1.1f)) * 0.7f;
                Vector3 reaching = Vector3.Scale(handsReaching, mirror) + feeler;
                Vector3 raised = Vector3.Scale(handsRaised, mirror) + feeler * 0.5f;

                Vector3 hand = Vector3.Lerp(Vector3.Lerp(rest, reaching, reach), raised, raise);
                Bend(arm, transform.TransformPoint(hand));
            }
        }

        private void PoseHead()
        {
            Vector3 ahead = transform.forward;
            if (LookTarget.HasValue)
            {
                Vector3 toTarget = LookTarget.Value - head.position;
                ahead = Vector3.RotateTowards(transform.forward, toTarget.normalized, maxHeadTurn * Mathf.Deg2Rad, 0f);
            }

            head.rotation = Quaternion.FromToRotation(transform.forward, ahead) * head.rotation;

            // Holds still, then snaps to a new angle a few times per second.
            int beat = Mathf.FloorToInt(Time.time * 6f + seed);
            Vector3 jerk = new Vector3(Jerk(beat, 1), Jerk(beat, 2), Jerk(beat, 3)) * (twitch * (1f + jawOpen));
            RotateAround(head, jerk.x, jerk.y, jerk.z);

            if (jaw != null)
            {
                RotateAround(jaw, jawOpen * jawAngle, 0f, 0f);
            }
        }

        private void RotateAround(Transform bone, float pitch, float yaw, float roll)
        {
            Quaternion turn = transform.rotation * Quaternion.Euler(pitch, yaw, roll) * Quaternion.Inverse(transform.rotation);
            bone.rotation = turn * bone.rotation;
        }

        private float Wander(int channel, float rate)
        {
            return Mathf.PerlinNoise(Time.time * rate + seed, channel * 7.3f) * 2f - 1f;
        }

        private float Jerk(int beat, int channel)
        {
            float value = Mathf.Repeat(Mathf.Sin(beat * 12.9898f + channel * 78.233f + seed) * 43758.5453f, 1f);
            return value > 0.72f ? (value - 0.86f) * 7f : 0f;
        }

        /// <summary>Turns two bones so that the end of the limb touches the target.</summary>
        private void Bend(Limb limb, Vector3 target)
        {
            Vector3 root = limb.upper.position;
            Vector3 toTarget = target - root;
            float upper = limb.UpperLength;
            float lower = limb.LowerLength;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upper - lower) + 0.01f, (upper + lower) * 0.999f);
            Vector3 axis = toTarget.normalized;

            Vector3 bend = Vector3.ProjectOnPlane(transform.TransformDirection(limb.bend), axis).normalized;
            float along = (distance * distance + upper * upper - lower * lower) / (2f * distance);
            float aside = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
            Vector3 joint = root + axis * along + bend * aside;

            limb.upper.rotation = Quaternion.FromToRotation(limb.lower.position - root, joint - root) * limb.upper.rotation;
            limb.lower.rotation = Quaternion.FromToRotation(limb.end.position - limb.lower.position, root + axis * distance - limb.lower.position) * limb.lower.rotation;
        }
    }
}
