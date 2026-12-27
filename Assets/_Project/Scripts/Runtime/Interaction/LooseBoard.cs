using Raidou.Core;
using Raidou.Player;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>
    /// A board or flap that carries the player only for a moment: it creaks, then tips away.
    /// One on a spring swings back up after a while. One without stays down.
    /// </summary>
    public class LooseBoard : MonoBehaviour
    {
        private const float ShakeSpeed = 34f;

        private enum State { Firm, Slipping, Falling, Down, Rising }

        [Tooltip("What tips. Its position is the hinge.")]
        [SerializeField] private Transform board;
        [SerializeField] private Collider shape;
        [Tooltip("Seconds from the first step until it tips.")]
        [SerializeField] private float holdTime = 0.9f;
        [SerializeField] private Vector3 tippedRotation = new Vector3(0f, 0f, -86f);
        [Tooltip("How far it drops as it tips, for a board that falls off.")]
        [SerializeField] private Vector3 tippedOffset;
        [SerializeField] private float tipTime = 0.35f;
        [Tooltip("Seconds until it swings back up. 0 means never.")]
        [SerializeField] private float returnTime = 2.4f;
        [SerializeField] private float shakeAngle = 1.4f;

        [Header("Sound")]
        [SerializeField] private AudioClip creakSound;
        [SerializeField] private AudioClip dropSound;
        [Tooltip("How far enemies hear it drop. 0 is silent.")]
        [SerializeField] private float noiseRadius;

        private PlayerController player;
        private State state;
        private Quaternion restRotation;
        private Vector3 restPosition;
        private float stateTime;

        public bool IsFirm => state == State.Firm;

        private void Awake()
        {
            restRotation = board.localRotation;
            restPosition = board.localPosition;
        }

        private void Start()
        {
            player = GameObject.FindGameObjectWithTag(GameTags.Player).GetComponent<PlayerController>();
        }

        private void Update()
        {
            stateTime += Time.deltaTime;
            switch (state)
            {
                case State.Firm:
                    if (player.IsGrounded && player.Ground == shape)
                    {
                        Sound.Play(creakSound, transform.position);
                        Enter(State.Slipping);
                    }

                    break;
                case State.Slipping:
                    Shake();
                    if (stateTime >= holdTime)
                    {
                        shape.enabled = false;
                        Sound.Play(dropSound, transform.position);
                        if (noiseRadius > 0f)
                        {
                            Noise.Make(transform.position, noiseRadius);
                        }

                        Enter(State.Falling);
                    }

                    break;
                case State.Falling:
                    float fallen = Mathf.Clamp01(stateTime / tipTime);
                    Tip(fallen * fallen);
                    if (fallen >= 1f)
                    {
                        Enter(State.Down);
                    }

                    break;
                case State.Down:
                    if (returnTime > 0f && stateTime >= returnTime)
                    {
                        Enter(State.Rising);
                    }

                    break;
                case State.Rising:
                    float raised = Mathf.Clamp01(stateTime / (tipTime * 2f));
                    Tip(1f - raised);
                    if (raised >= 1f)
                    {
                        shape.enabled = true;
                        Enter(State.Firm);
                    }

                    break;
            }
        }

        private void Enter(State next)
        {
            state = next;
            stateTime = 0f;
        }

        private void Shake()
        {
            float strength = shakeAngle * Mathf.Lerp(0.4f, 1f, stateTime / holdTime);
            board.localRotation = restRotation * Quaternion.Euler(Wobble(1f) * strength, 0f, Wobble(7f) * strength);
        }

        private void Tip(float amount)
        {
            board.localRotation = Quaternion.Slerp(restRotation, restRotation * Quaternion.Euler(tippedRotation), amount);
            board.localPosition = restPosition + tippedOffset * amount;
        }

        private static float Wobble(float seed)
        {
            return Mathf.PerlinNoise(Time.time * ShakeSpeed, seed) * 2f - 1f;
        }
    }
}
