using System.Collections.Generic;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>
    /// A chain, cable or rope that hangs from this object. The player can hold on to it, climb it and swing from it.
    /// It swings along its red arrow. The loose end trails behind, and it keeps swinging after the player let go.
    /// </summary>
    [DefaultExecutionOrder(-20)] // Before the player, who reads where it is.
    public class SwingRope : MonoBehaviour
    {
        private const int ConstraintPasses = 8;
        private const float MaxStep = 1f / 30f;
        private const float SleepDistance = 110f;
        private const float IdleSway = 0.8f;
        private const float SideReach = 2f; // Depth is hard to judge on the screen, so the hands reach further that way.

        private static readonly List<SwingRope> Ropes = new List<SwingRope>();

        [Header("Shape")]
        [Tooltip("How far it hangs down, in units.")]
        [SerializeField] private float length = 30f;
        [Tooltip("The highest place the hands can hold, measured down from the top.")]
        [SerializeField] private float highestGrip = 6f;
        [Tooltip("The lowest place the hands can hold, measured up from the end.")]
        [SerializeField] private float gripAboveEnd = 0.5f;
        [Tooltip("How far the player's body is from the middle of it. More for thick things.")]
        [SerializeField] private float thickness = 0.8f;

        [Header("Winch")]
        [Tooltip("How fast it runs out while the player hangs on it, in units per second. 0 holds firm.")]
        [SerializeField] private float slipSpeed;
        [Tooltip("How far it can run out.")]
        [SerializeField] private float maxSlip;
        [SerializeField] private float rewindSpeed = 9f;

        [Header("Look")]
        [Tooltip("The bones of a bending rope, from the top down and evenly spaced. Leave empty if it swings in one piece.")]
        [SerializeField] private Transform[] bones;
        [Tooltip("What swings when it is all one piece.")]
        [SerializeField] private Transform stiffBody;
        [SerializeField] private float gravity = 45f;
        [SerializeField] private float drag = 0.35f;

        [Header("Noise")]
        [Tooltip("How far enemies hear it creak at the end of each swing. 0 is silent.")]
        [SerializeField] private float noiseRadius;

        private Transform player;
        private Vector3[] points;
        private Vector3[] lastPoints;
        private Quaternion stiffRest;
        private Vector3 heldPoint;
        private float heldAt;
        private float slipped;
        private float swaySeed;
        private float wind;
        private float nextWind;

        /// <summary>Everything in the level that can be swung from.</summary>
        public static IReadOnlyList<SwingRope> All => Ropes;

        public bool IsHeld { get; private set; }
        /// <summary>How far the winch let the rope down this frame, together with whoever hangs on it.</summary>
        public float SlipStep { get; private set; }
        public Vector3 Top => transform.position;
        /// <summary>The direction it swings in.</summary>
        public Vector3 Axis => transform.right;
        public float Thickness => thickness;
        public float NoiseRadius => noiseRadius;
        /// <summary>How hard a draught pushes it along its axis, in units per second squared.</summary>
        public float Wind => wind;
        public float HighestGrip => highestGrip;
        public float LowestGrip => HangingLength - gripAboveEnd;
        private float HangingLength => length + slipped;

        private void Awake()
        {
            // A stiff one is a single pendulum. A bending one gets a point for every bone.
            int count = stiffBody != null ? 2 : bones.Length;
            points = new Vector3[count];
            lastPoints = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                points[i] = lastPoints[i] = Top + Vector3.down * (HangingLength * i / (count - 1));
            }

            stiffRest = stiffBody != null ? stiffBody.rotation : Quaternion.identity;
            swaySeed = transform.position.x * 0.37f;
        }

        private void OnEnable()
        {
            Ropes.Add(this);
        }

        private void OnDisable()
        {
            Ropes.Remove(this);
        }

        private void Start()
        {
            player = GameObject.FindGameObjectWithTag(Core.GameTags.Player).transform;
        }

        private void Update()
        {
            wind = nextWind;
            nextWind = 0f;

            float before = slipped;
            float slipTarget = IsHeld ? maxSlip : 0f;
            slipped = Mathf.MoveTowards(slipped, slipTarget, (IsHeld ? slipSpeed : rewindSpeed) * Time.deltaTime);
            SlipStep = slipped - before;
        }

        private void LateUpdate()
        {
            if (Time.deltaTime <= 0f || (player.position - Top).sqrMagnitude > SleepDistance * SleepDistance)
            {
                return;
            }

            Simulate(Mathf.Min(Time.deltaTime, MaxStep));
            Show();
        }

        /// <summary>Finds the place at the height of the hands. Returns false if the hands are too far away from it.</summary>
        public bool TryReach(Vector3 hands, float reach, out float grip)
        {
            float spacing = HangingLength / (points.Length - 1);
            for (int i = 1; i < points.Length; i++)
            {
                Vector3 above = points[i - 1];
                Vector3 below = points[i];
                bool isLast = i == points.Length - 1;
                if (hands.y > above.y || (hands.y < below.y && !isLast))
                {
                    continue;
                }

                float along = Mathf.InverseLerp(above.y, below.y, hands.y);
                grip = Mathf.Clamp((i - 1 + along) * spacing, highestGrip, LowestGrip);
                Vector3 place = PointAt(grip);
                Vector3 gap = place - hands;
                float ahead = Mathf.Abs(Vector3.Dot(gap, Axis));
                float beside = Mathf.Abs(Vector3.Dot(gap, transform.forward));
                return ahead < reach + thickness && beside < reach * SideReach && Mathf.Abs(gap.y) < reach;
            }

            grip = 0f;
            return false;
        }

        /// <summary>Call every frame while the player hangs on it.</summary>
        /// <param name="hand">Where the hands are.</param>
        /// <param name="grip">How far that is below the top.</param>
        public void Hold(Vector3 hand, float grip)
        {
            IsHeld = true;
            heldPoint = hand;
            heldAt = grip;
        }

        public void LetGo()
        {
            IsHeld = false;
        }

        /// <summary>Blows it along its axis for one frame.</summary>
        public void Blow(float strength)
        {
            nextWind += strength;
        }

        /// <summary>Gives the lower end a shove, in units per second.</summary>
        public void Shove(Vector3 velocity)
        {
            for (int i = 1; i < points.Length; i++)
            {
                lastPoints[i] = points[i] - velocity * (Time.deltaTime * i / (points.Length - 1));
            }
        }

        private void Simulate(float step)
        {
            float spacing = HangingLength / (points.Length - 1);
            float sway = (Mathf.PerlinNoise(Time.time * 0.35f, swaySeed) - 0.5f) * 2f * IdleSway;
            Vector3 force = Vector3.down * gravity + Axis * (wind + sway);
            float keep = Mathf.Exp(-drag * step);

            for (int i = 1; i < points.Length; i++)
            {
                Vector3 velocity = (points[i] - lastPoints[i]) * keep;
                lastPoints[i] = points[i];
                points[i] += velocity + force * (step * step);
            }

            for (int pass = 0; pass < ConstraintPasses; pass++)
            {
                points[0] = Top;
                PullTight(spacing);
                for (int i = 1; i < points.Length; i++)
                {
                    Vector3 link = points[i] - points[i - 1];
                    float correction = 1f - spacing / Mathf.Max(link.magnitude, 0.001f);
                    bool isUpperFixed = i == 1 || IsAbovePlayer(i - 1, spacing);
                    if (isUpperFixed)
                    {
                        points[i] -= link * correction;
                    }
                    else
                    {
                        points[i - 1] += link * (correction * 0.5f);
                        points[i] -= link * (correction * 0.5f);
                    }
                }
            }

            PullTight(spacing);
        }

        private bool IsAbovePlayer(int index, float spacing)
        {
            return IsHeld && index * spacing <= heldAt;
        }

        /// <summary>The player's weight stretches everything above the hands into a straight line.</summary>
        private void PullTight(float spacing)
        {
            if (!IsHeld)
            {
                return;
            }

            Vector3 down = (heldPoint - Top).normalized;
            for (int i = 1; i < points.Length; i++)
            {
                if (IsAbovePlayer(i, spacing) || (i == points.Length - 1 && stiffBody != null))
                {
                    points[i] = Top + down * (i * spacing);
                }
            }
        }

        private Vector3 PointAt(float distance)
        {
            float place = Mathf.Clamp(distance / HangingLength, 0f, 1f) * (points.Length - 1);
            int above = Mathf.Min((int)place, points.Length - 2);
            return Vector3.Lerp(points[above], points[above + 1], place - above);
        }

        private void Show()
        {
            if (stiffBody != null)
            {
                stiffBody.rotation = Quaternion.FromToRotation(Vector3.down, points[1] - points[0]) * stiffRest;
                return;
            }

            // The spare links wait inside the drum at the top until the winch lets them out.
            float spare = maxSlip - slipped;
            float spacing = (length + maxSlip) / (bones.Length - 1);
            for (int i = 0; i < bones.Length; i++)
            {
                float distance = i * spacing - spare;
                Vector3 place = distance < 0f ? Top : PointAt(distance);
                Vector3 next = distance < 0f ? Top : PointAt(Mathf.Min(distance + spacing * 0.5f, HangingLength));
                Vector3 previous = distance <= 0f ? place + Vector3.up : PointAt(distance - spacing * 0.5f);
                bones[i].SetPositionAndRotation(place, Quaternion.FromToRotation(Vector3.down, next - previous) * transform.rotation);
            }
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawLine(Top, Top + Vector3.down * length);
            Gizmos.DrawWireSphere(Top + Vector3.down * highestGrip, 0.4f);
            Gizmos.DrawWireSphere(Top + Vector3.down * (length - gripAboveEnd), 0.4f);
        }
    }
}
