using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// Holding grab clings to climbable surfaces and to any ledge within reach.
    /// Letting go drops the player; pushing toward the ledge, up, or jump pulls them onto it.
    /// </summary>
    public class PlayerClimbing : MonoBehaviour
    {
        private const float ChestHeight = 2.4f;
        private const float MinLedgeHeight = 1.2f;
        private const float LedgeProbeStep = 0.3f;
        private const float WallGap = 0.12f;
        private const float SettleSpeed = 16f;
        private const float InputThreshold = 0.5f;
        private const float RegrabDelay = 0.35f;
        private const float PullUpClearance = 0.12f;
        private const float PullUpRiseShare = 0.6f;

        private enum Mode { None, Climbing, Hanging, PullingUp }

        private struct Ledge
        {
            public Vector3 HangPoint;
            public Vector3 StandPoint;
            public Vector3 Normal;
            public float Height;
            public Collider Surface;
        }

        [Tooltip("Surfaces that can be climbed anywhere, such as ladders and railings.")]
        [SerializeField] private LayerMask climbableMask = 1 << 9;
        [Tooltip("Layers whose edges can be grabbed as ledges.")]
        [SerializeField] private LayerMask ledgeMask = (1 << 6) | (1 << 7) | (1 << 8) | (1 << 9);
        [SerializeField] private float climbSpeed = 7f;
        [SerializeField] private float shimmySpeed = 4f;
        [Tooltip("How far in front of the body the hands can grab.")]
        [SerializeField] private float grabDistance = 1.5f;
        [Tooltip("How high above the feet a ledge can be caught.")]
        [SerializeField] private float ledgeReach = 5.3f;
        [Tooltip("How far below the ledge the feet hang.")]
        [SerializeField] private float hangHeight = 3.3f;
        [SerializeField] private float pullUpTime = 0.45f;
        [Tooltip("Speed of the hop away from a wall when jumping off it.")]
        [SerializeField] private Vector2 wallHop = new Vector2(8f, 14f);

        private CharacterController controller;
        private PlayerController player;
        private PlayerInput input;
        private PlayerHands hands;

        private Mode mode;
        private Platform platform;
        private Ledge ledge;
        private Vector3 surfaceNormal;
        private Vector3 pullUpStart;
        private float pullUpProgress;
        private float nextGrabTime;
        private bool mustReleaseGrab;
        private bool ignoreDown;

        public bool IsActive => mode != Mode.None;
        public bool IsHanging => mode == Mode.Hanging;
        /// <summary>How fast the climb animation should play, from 0 (still) to 1.</summary>
        public float MoveRate { get; private set; }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            player = GetComponent<PlayerController>();
            input = GetComponent<PlayerInput>();
            hands = GetComponent<PlayerHands>();
        }

        /// <summary>Runs climbing for this frame. Returns true while climbing controls the player.</summary>
        public bool Tick()
        {
            if (!input.GrabHeld)
            {
                mustReleaseGrab = false;
            }

            RidePlatform();
            if (mode == Mode.PullingUp)
            {
                PullUp();
            }
            else if (mode == Mode.None)
            {
                TryGrab();
            }
            else if (!input.GrabHeld)
            {
                LetGo();
            }
            else if (mode == Mode.Hanging)
            {
                Hang();
            }
            else
            {
                Climb();
            }

            return IsActive;
        }

        /// <summary>Keeps hold of something that moves.</summary>
        private void RidePlatform()
        {
            if (!IsActive || platform == null || platform.Step == Vector3.zero)
            {
                return;
            }

            ledge.HangPoint += platform.Step;
            ledge.StandPoint += platform.Step;
            ledge.Height += platform.Step.y;
            pullUpStart += platform.Step;
            if (controller.enabled)
            {
                controller.Move(platform.Step);
            }
        }

        private void TryGrab()
        {
            if (!input.GrabHeld || mustReleaseGrab || hands.IsHolding || Time.time < nextGrabTime)
            {
                return;
            }

            if (!player.IsGrounded && TryFindLedge(transform.forward, out ledge))
            {
                if (ledge.Height - transform.position.y < hangHeight && WantsUp(ledge.Normal))
                {
                    StartPullUp(); // Low enough to vault without hanging first.
                }
                else
                {
                    StartHanging();
                }
            }
            else if (TryFindSurface(transform.position, transform.forward, out RaycastHit hit))
            {
                mode = Mode.Climbing;
                platform = hit.collider.GetComponentInParent<Platform>();
                surfaceNormal = Flatten(hit.normal);
                player.Face(-surfaceNormal);

                // The same key walks toward the camera and climbs down, so wait for a fresh press.
                ignoreDown = input.Move.y < -InputThreshold;
            }
        }

        private void StartHanging()
        {
            mode = Mode.Hanging;
            platform = ledge.Surface.GetComponentInParent<Platform>();
            player.Face(-ledge.Normal);
        }

        private void Hang()
        {
            Vector3 before = transform.position;
            Vector3 toHangPoint = ledge.HangPoint - before;
            float maxStep = SettleSpeed * Time.deltaTime;
            controller.Move(Vector3.ClampMagnitude(toHangPoint, maxStep));
            MoveRate = 0f;

            bool isBlocked = (transform.position - before).magnitude < maxStep * 0.1f;
            if (toHangPoint.magnitude > maxStep && !isBlocked)
            {
                return;
            }

            if (WantsUp(ledge.Normal))
            {
                StartPullUp();
                return;
            }

            float side = SideInput(ledge.Normal);
            if (Mathf.Abs(side) < InputThreshold)
            {
                return;
            }

            // Shimmy only as far as the ledge continues.
            Vector3 start = transform.position;
            controller.Move(Tangent(ledge.Normal) * side * shimmySpeed * Time.deltaTime);
            if (TryFindLedge(-ledge.Normal, out Ledge next) && Mathf.Abs(next.Height - ledge.Height) < 0.3f)
            {
                ledge = next;
                MoveRate = 1f;
            }
            else
            {
                controller.Move(start - transform.position);
            }
        }

        private void Climb()
        {
            if (input.JumpPressed)
            {
                LetGo();
                player.Launch(surfaceNormal * wallHop.x + Vector3.up * wallHop.y);
                return;
            }

            float towardWall = Vector3.Dot(new Vector3(input.Move.x, 0f, 0f), -surfaceNormal);
            ignoreDown &= input.Move.y < -InputThreshold;
            float up = ignoreDown ? 0f : Mathf.Clamp(input.Move.y + towardWall, -1f, 1f);
            float side = SideInput(surfaceNormal);

            if (up > InputThreshold && TryFindLedge(-surfaceNormal, out Ledge top) && top.Height - transform.position.y <= hangHeight)
            {
                ledge = top;
                StartPullUp();
                return;
            }

            if (up < -InputThreshold && player.IsGrounded)
            {
                LetGo();
                mustReleaseGrab = true;
                return;
            }

            Vector3 move = Vector3.zero;
            float distance = climbSpeed * Time.deltaTime;
            move += KeepOnSurface(Vector3.up * up * distance);
            move += KeepOnSurface(Tangent(surfaceNormal) * side * distance);

            if (!TryFindSurface(transform.position, -surfaceNormal, out RaycastHit hit))
            {
                LetGo();
                return;
            }

            float gap = hit.distance - controller.radius - WallGap;
            controller.Move(move - surfaceNormal * gap);
            MoveRate = Mathf.Clamp01(move.magnitude / distance);
        }

        private Vector3 KeepOnSurface(Vector3 move)
        {
            return TryFindSurface(transform.position + move, -surfaceNormal, out _) ? move : Vector3.zero;
        }

        private void StartPullUp()
        {
            mode = Mode.PullingUp;
            platform = ledge.Surface.GetComponentInParent<Platform>();
            MoveRate = 1f;
            pullUpStart = transform.position;
            pullUpProgress = 0f;
            player.Face(-ledge.Normal);

            // The path was checked for room, so collisions would only catch on the edge.
            controller.enabled = false;
        }

        private void PullUp()
        {
            pullUpProgress = Mathf.Min(1f, pullUpProgress + Time.deltaTime / pullUpTime);

            float rise = Mathf.SmoothStep(0f, 1f, pullUpProgress / PullUpRiseShare);
            float forward = Mathf.SmoothStep(0f, 1f, (pullUpProgress - PullUpRiseShare) / (1f - PullUpRiseShare));
            Vector3 position = Vector3.Lerp(pullUpStart, ledge.StandPoint, forward);
            position.y = Mathf.Lerp(pullUpStart.y, ledge.StandPoint.y, rise);
            transform.position = position;

            if (pullUpProgress >= 1f)
            {
                Physics.SyncTransforms();
                controller.enabled = true;
                mode = Mode.None;
                mustReleaseGrab = true;
            }
        }

        /// <summary>Something pulled the player off. The grab key has to be let go before it works again.</summary>
        public void LoseGrip()
        {
            if (mode == Mode.Climbing || mode == Mode.Hanging)
            {
                LetGo();
                mustReleaseGrab = true;
            }
        }

        private void LetGo()
        {
            mode = Mode.None;
            nextGrabTime = Time.time + RegrabDelay;
        }

        private bool TryFindSurface(Vector3 feet, Vector3 direction, out RaycastHit hit)
        {
            // Railings use trigger boxes as climbing surfaces, so triggers count here.
            return Physics.Raycast(feet + Vector3.up * ChestHeight, direction, out hit,
                controller.radius + grabDistance, climbableMask, QueryTriggerInteraction.Collide);
        }

        private bool TryFindLedge(Vector3 direction, out Ledge found)
        {
            float radius = controller.radius;
            for (float ahead = radius + LedgeProbeStep; ahead <= radius + grabDistance; ahead += LedgeProbeStep)
            {
                Vector3 above = transform.position + direction * ahead + Vector3.up * ledgeReach;
                if (RaycastLedge(above, Vector3.down, ledgeReach - MinLedgeHeight, out RaycastHit top) &&
                    top.normal.y > 0.7f &&
                    TryMeasureLedge(direction, top.point.y, ahead, out found))
                {
                    return true;
                }
            }

            found = default;
            return false;
        }

        private bool TryMeasureLedge(Vector3 direction, float height, float ahead, out Ledge found)
        {
            found = default;
            Vector3 feet = transform.position;
            Vector3 edgeLevel = new Vector3(feet.x, height - 0.15f, feet.z);
            if (!RaycastLedge(edgeLevel, direction, ahead + 0.5f, out RaycastHit face) || Mathf.Abs(face.normal.y) > 0.5f)
            {
                return false;
            }

            float radius = controller.radius;
            Vector3 normal = Flatten(face.normal);
            Vector3 edge = new Vector3(face.point.x, height, face.point.z);

            found.Normal = normal;
            found.Height = height;
            found.Surface = face.collider;
            found.HangPoint = edge + normal * (radius + WallGap) + Vector3.down * hangHeight;
            found.StandPoint = edge - normal * (radius + 0.2f) + Vector3.up * PullUpClearance;

            return HasFloor(found.StandPoint) && HasRoomToClimb(feet, found.StandPoint);
        }

        /// <summary>Rejects tops too thin to stand on, such as railings.</summary>
        private bool HasFloor(Vector3 standPoint)
        {
            return RaycastLedge(standPoint + Vector3.up, Vector3.down, 1.5f, out _);
        }

        /// <summary>Checks the way straight up past the edge, then forward onto it.</summary>
        private bool HasRoomToClimb(Vector3 feet, Vector3 standPoint)
        {
            float radius = controller.radius * 0.85f;
            Vector3 low = Vector3.up * (radius + PullUpClearance);
            Vector3 high = Vector3.up * (ChestHeight + PullUpClearance);
            float rise = Mathf.Max(0f, standPoint.y - feet.y);
            Vector3 raised = new Vector3(feet.x, standPoint.y, feet.z);
            Vector3 across = standPoint - raised;

            return !Physics.CapsuleCast(feet + low, feet + high, radius, Vector3.up, rise, ledgeMask, QueryTriggerInteraction.Ignore)
                && !Physics.CapsuleCast(raised + low, raised + high, radius, across.normalized, across.magnitude, ledgeMask, QueryTriggerInteraction.Ignore);
        }

        private bool RaycastLedge(Vector3 origin, Vector3 direction, float distance, out RaycastHit hit)
        {
            return Physics.Raycast(origin, direction, out hit, distance, ledgeMask, QueryTriggerInteraction.Ignore);
        }

        private bool WantsUp(Vector3 normal)
        {
            Vector3 move = new Vector3(input.Move.x, 0f, input.Move.y);
            return input.JumpPressed || input.Move.y > InputThreshold || Vector3.Dot(move, -normal) > InputThreshold;
        }

        private float SideInput(Vector3 normal)
        {
            return Vector3.Dot(Vector3.right, Tangent(normal)) * input.Move.x;
        }

        private static Vector3 Tangent(Vector3 normal)
        {
            return Vector3.Cross(Vector3.up, normal);
        }

        private static Vector3 Flatten(Vector3 direction)
        {
            direction.y = 0f;
            return direction.normalized;
        }
    }
}
