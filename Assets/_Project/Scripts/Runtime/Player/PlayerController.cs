using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// Moves the player: walking, running, sneaking, sliding and jumping.
    /// Hands over to <see cref="PlayerClimbing"/> on a wall or ledge, to <see cref="PlayerSwinging"/> on a rope,
    /// to <see cref="PlayerSnare"/> while something holds the player, to <see cref="PlayerTeamwork"/> while the companion helps
    /// and to <see cref="PlayerFalling"/> after a hard fall.
    /// </summary>
    [RequireComponent(typeof(CharacterController), typeof(PlayerInput))]
    [RequireComponent(typeof(PlayerClimbing), typeof(PlayerHands), typeof(PlayerSnare))]
    [RequireComponent(typeof(PlayerSwinging), typeof(PlayerFalling), typeof(PlayerTeamwork))]
    public class PlayerController : MonoBehaviour
    {
        private const float GroundStickSpeed = 6f;
        private const float GroundProbeDistance = 0.35f;
        private const float SafeGroundProbe = 2f;
        private const float MinMoveInput = 0.1f;
        private const float SharpTurn = 120f;

        [Header("Movement")]
        [SerializeField] private float moveSpeed = 10f;
        [SerializeField] private float sprintSpeed = 15f;
        [SerializeField] private float sneakSpeed = 5f;
        [Tooltip("How quickly the player builds up speed, in units per second squared.")]
        [SerializeField] private float acceleration = 50f;
        [Tooltip("How quickly the player skids to a stop.")]
        [SerializeField] private float deceleration = 65f;
        [Tooltip("Steering strength in the air. Low values commit the player to a jump.")]
        [SerializeField] private float airAcceleration = 20f;
        [SerializeField] private float rotationSpeed = 12f;

        [Header("Jump")]
        [SerializeField] private float jumpHeight = 5f;
        [SerializeField] private float gravity = -45f;
        [Tooltip("Extra gravity on the way down, so jumps feel weighty.")]
        [SerializeField] private float fallGravityMultiplier = 1.5f;
        [Tooltip("How long after leaving a ledge a jump still works.")]
        [SerializeField] private float coyoteTime = 0.12f;
        [Tooltip("How long before landing a jump press is remembered.")]
        [SerializeField] private float jumpBufferTime = 0.12f;

        [Header("Sneak and slide")]
        [SerializeField] private float sneakHeight = 3.2f;
        [SerializeField] private float slideSpeed = 20f;
        [SerializeField] private float slideDuration = 0.65f;

        [Header("World")]
        [Tooltip("Layers the player can stand on.")]
        [SerializeField] private LayerMask groundMask = ~(1 << 3);
        [Tooltip("Falling this far below the last safe spot puts the player back there.")]
        [SerializeField] private float respawnFallDistance = 60f;

        private CharacterController controller;
        private PlayerInput input;
        private PlayerClimbing climbing;
        private PlayerHands hands;
        private PlayerSnare snare;
        private PlayerSwinging swinging;
        private PlayerFalling falling;
        private PlayerTeamwork teamwork;
        private Platform platform;

        private Vector3 planarVelocity;
        private Vector3 lastSafePosition;
        private float verticalSpeed;
        private float standingHeight;
        private float bodyBase;
        private float coyoteTimeLeft;
        private float jumpBufferLeft;
        private float slideTimeLeft;
        private Vector3 drift;
        private bool isLow;
        private bool isGroundSafe;
        private bool wasSneakHeld;

        public bool IsGrounded { get; private set; }
        /// <summary>What the player stands on, or null in the air.</summary>
        public Collider Ground { get; private set; }
        public bool IsSliding => slideTimeLeft > 0f;
        /// <summary>True while sneaking, which keeps the player hidden from nearby enemies.</summary>
        public bool IsCrouching => isLow && !IsSliding;
        public Vector3 Velocity => planarVelocity + Vector3.up * verticalSpeed;
        public float Speed => planarVelocity.magnitude;
        /// <summary>True while the player hangs on to something that will not move with them.</summary>
        public bool IsHoldingOn => IsHanging || hands.IsDragging || snare.IsCaught || teamwork.IsBusy;
        /// <summary>True while the hands carry the player's own weight, on a wall, a ledge or a rope.</summary>
        public bool IsHanging => climbing.IsActive || swinging.IsActive;
        /// <summary>True while a hard fall keeps the player on the floor.</summary>
        public bool IsDown => falling.IsDown;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInput>();
            climbing = GetComponent<PlayerClimbing>();
            hands = GetComponent<PlayerHands>();
            snare = GetComponent<PlayerSnare>();
            swinging = GetComponent<PlayerSwinging>();
            falling = GetComponent<PlayerFalling>();
            teamwork = GetComponent<PlayerTeamwork>();

            standingHeight = controller.height;
            bodyBase = controller.center.y - controller.height * 0.5f;
            lastSafePosition = transform.position;
        }

        private void Update()
        {
            if (Time.deltaTime <= 0f)
            {
                return;
            }

            Vector3 pull = drift;
            drift = Vector3.zero;

            RidePlatform();
            CheckGround();
            if (falling.Tick())
            {
                LieStill();
                return;
            }

            bool jumpUsedToThrow = hands.Tick();
            if (snare.Tick())
            {
                SetLow(isLow && !CanStand());
                StopMoving();
                return;
            }

            if (teamwork.Tick() || swinging.Tick() || climbing.Tick())
            {
                StopMoving();
                return;
            }

            UpdateJumpTimers(jumpUsedToThrow);
            UpdateSneakAndSlide();
            UpdatePlanarVelocity();
            Turn();
            UpdateVerticalSpeed();
            Move();
            GiveWay(pull);
            RespawnAfterFall();
        }

        /// <summary>Turns the player to face a direction at once.</summary>
        public void Face(Vector3 direction)
        {
            transform.rotation = Quaternion.LookRotation(direction);
        }

        /// <summary>Launches the player, for example when hopping off a wall.</summary>
        public void Launch(Vector3 velocity)
        {
            planarVelocity = new Vector3(velocity.x, 0f, velocity.z);
            verticalSpeed = velocity.y;
            IsGrounded = false;
        }

        /// <summary>Stops at once.</summary>
        public void Halt()
        {
            planarVelocity = Vector3.zero;
            verticalSpeed = 0f;
        }

        /// <summary>Drags the player along for one frame, for example with a strong draught. Someone who is holding on stays put.</summary>
        public void Drift(Vector3 velocity)
        {
            drift += velocity;
        }

        /// <summary>Tears the player off whatever they are holding on to. They have to grab again.</summary>
        public void LoseGrip()
        {
            climbing.LoseGrip();
            swinging.LoseGrip();
            hands.LoseGrip();
        }

        /// <summary>Moves the player somewhere else, standing still.</summary>
        public void Teleport(Vector3 position)
        {
            teamwork.Stop();
            controller.enabled = false;
            transform.position = position;
            controller.enabled = true;
            lastSafePosition = position;
            planarVelocity = Vector3.zero;
            verticalSpeed = 0f;
        }

        /// <summary>Puts the player back where they last stood safely.</summary>
        public void ReturnToSafety()
        {
            Teleport(lastSafePosition);
        }

        private void RidePlatform()
        {
            if (platform != null && IsGrounded && !IsHoldingOn)
            {
                controller.Move(platform.Step);
            }
        }

        private void CheckGround()
        {
            Vector3 origin = transform.position + Vector3.up * (bodyBase + controller.radius);
            RaycastHit hit = default;
            IsGrounded = verticalSpeed <= 0f && controller.enabled && Physics.SphereCast(
                origin, controller.radius * 0.95f, Vector3.down, out hit, GroundProbeDistance, groundMask, QueryTriggerInteraction.Ignore);

            StandOn(IsGrounded ? hit.collider : null);
            if (IsGrounded && isGroundSafe && falling.IsSteady && IsFullySupported())
            {
                lastSafePosition = transform.position;
            }
        }

        private void StandOn(Collider ground)
        {
            if (ground == Ground)
            {
                return;
            }

            // Nobody should wake up on something that moves away or gives way.
            Ground = ground;
            platform = ground != null ? ground.GetComponentInParent<Platform>() : null;
            isGroundSafe = ground != null && platform == null && ground.GetComponentInParent<LooseBoard>() == null;
        }

        private bool IsFullySupported()
        {
            return HasGroundAt(Vector3.forward) && HasGroundAt(Vector3.back) && HasGroundAt(Vector3.left) && HasGroundAt(Vector3.right);
        }

        private bool HasGroundAt(Vector3 direction)
        {
            Vector3 origin = transform.position + direction * SafeGroundProbe + Vector3.up;
            return Physics.Raycast(origin, Vector3.down, 2f, groundMask, QueryTriggerInteraction.Ignore);
        }

        private void UpdateJumpTimers(bool ignorePress)
        {
            coyoteTimeLeft = IsGrounded ? coyoteTime : coyoteTimeLeft - Time.deltaTime;
            jumpBufferLeft = input.JumpPressed && !ignorePress ? jumpBufferTime : jumpBufferLeft - Time.deltaTime;
        }

        private void UpdateSneakAndSlide()
        {
            bool sneakPressed = input.SneakHeld && !wasSneakHeld;
            wasSneakHeld = input.SneakHeld;

            bool isRunning = Speed > (moveSpeed + sprintSpeed) * 0.5f;
            if (sneakPressed && isRunning && IsGrounded && !hands.IsHolding)
            {
                slideTimeLeft = slideDuration;
                planarVelocity = planarVelocity.normalized * slideSpeed;
            }
            else if (IsSliding)
            {
                slideTimeLeft = IsGrounded ? slideTimeLeft - Time.deltaTime : 0f;
            }

            bool wantsLow = IsSliding || (input.SneakHeld && IsGrounded && !hands.IsDragging);
            SetLow(wantsLow || (isLow && !CanStand()));
        }

        private void UpdatePlanarVelocity()
        {
            if (IsSliding)
            {
                // Ease from full slide speed down to sneaking pace.
                float speed = Mathf.Lerp(sneakSpeed, slideSpeed, slideTimeLeft / slideDuration);
                planarVelocity = Vector3.ClampMagnitude(planarVelocity, speed);
                return;
            }

            Vector3 wish = new Vector3(input.Move.x, 0f, input.Move.y);
            float speedLimit = isLow ? sneakSpeed : input.RunHeld ? sprintSpeed : moveSpeed;

            if (hands.IsDragging)
            {
                wish = hands.LimitToDragAxis(wish);
                speedLimit = hands.DragSpeed;
            }

            float rate = airAcceleration;
            if (IsGrounded)
            {
                rate = wish.magnitude < MinMoveInput ? deceleration : acceleration;
            }

            planarVelocity = Vector3.MoveTowards(planarVelocity, wish * speedLimit, rate * Time.deltaTime);
        }

        /// <summary>The body faces where the player walks. Only the head and the flashlight follow the mouse.</summary>
        private void Turn()
        {
            Vector3 wish = new Vector3(input.Move.x, 0f, input.Move.y);
            if (wish.magnitude < MinMoveInput || IsSliding || hands.IsDragging)
            {
                return;
            }

            float turn = AngleTo(wish);
            float away = AngleTo(Vector3.forward);
            bool turnsItsBack = away * turn > 0f && Mathf.Abs(away) < Mathf.Abs(turn);
            if (Mathf.Abs(turn) > SharpTurn && turnsItsBack)
            {
                // Turn around past the camera instead, so the eyes can stay on the mouse the whole way.
                turn -= 360f * Mathf.Sign(turn);
            }

            float step = turn * Mathf.Min(1f, rotationSpeed * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + step, 0f);
        }

        private float AngleTo(Vector3 direction)
        {
            return Vector3.SignedAngle(transform.forward, direction, Vector3.up);
        }

        private void UpdateVerticalSpeed()
        {
            bool canJump = coyoteTimeLeft > 0f && !hands.IsHolding && (!isLow || CanStand());
            if (jumpBufferLeft > 0f && canJump)
            {
                verticalSpeed = Mathf.Sqrt(-2f * gravity * jumpHeight);
                jumpBufferLeft = 0f;
                coyoteTimeLeft = 0f;
                slideTimeLeft = 0f;
                IsGrounded = false;
                SetLow(false);
            }
            else if (IsGrounded)
            {
                verticalSpeed = -GroundStickSpeed;
            }
            else
            {
                float multiplier = verticalSpeed < 0f ? fallGravityMultiplier : 1f;
                verticalSpeed += gravity * multiplier * Time.deltaTime;
            }
        }

        private void Move()
        {
            Vector3 before = transform.position;
            Vector3 step = planarVelocity * Time.deltaTime;
            if (hands.IsDragging)
            {
                step = hands.Drag(step);
            }

            CollisionFlags hits = controller.Move(step + Vector3.up * verticalSpeed * Time.deltaTime);
            if ((hits & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
            {
                verticalSpeed = 0f;
            }

            // Lose the speed a wall took away, so the player does not run on the spot.
            Vector3 actual = (transform.position - before) / Time.deltaTime;
            actual.y = 0f;
            planarVelocity = Vector3.ClampMagnitude(actual, planarVelocity.magnitude);
        }

        private void GiveWay(Vector3 pull)
        {
            if (pull != Vector3.zero && !hands.IsDragging)
            {
                controller.Move(pull * Time.deltaTime);
            }
        }

        private void StopMoving()
        {
            planarVelocity = Vector3.zero;
            jumpBufferLeft = 0f;
            coyoteTimeLeft = 0f;
            slideTimeLeft = 0f;
            if (IsHanging || teamwork.IsBusy)
            {
                verticalSpeed = 0f;
            }
        }

        private void LieStill()
        {
            StopMoving();
            hands.LoseGrip();
            if (!falling.IsBlackedOut)
            {
                UpdateVerticalSpeed();
                Move();
            }
        }

        private void RespawnAfterFall()
        {
            if (transform.position.y > lastSafePosition.y - respawnFallDistance)
            {
                return;
            }

            falling.BlackOut();
        }

        private void SetLow(bool low)
        {
            if (isLow == low)
            {
                return;
            }

            isLow = low;
            controller.height = low ? sneakHeight : standingHeight;
            controller.center = Vector3.up * (bodyBase + controller.height * 0.5f);
        }

        private bool CanStand()
        {
            float radius = controller.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.up * (bodyBase + controller.radius);
            float distance = standingHeight - controller.radius - radius;
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance, groundMask, QueryTriggerInteraction.Ignore);
        }
    }
}
