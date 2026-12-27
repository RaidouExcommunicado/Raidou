using System.Collections;
using Raidou.Core;
using Raidou.Player;
using UnityEngine;
using UnityEngine.Events;

namespace Raidou.Companions
{
    /// <summary>
    /// Where the companion hides until the player finds them. They hum, run into a corner when someone comes too close,
    /// come out again when the player calls, and join as soon as the player takes their hand.
    /// </summary>
    [DefaultExecutionOrder(-300)] // Before the checkpoints, one of which it switches on.
    public class FirstMeeting : MonoBehaviour
    {
        private const float CornerSpeed = 16f;
        private const float ApproachSpeed = 5f;
        private const float StepLength = 3f;

        private static readonly float[] WaysAround = { 0f, 45f, -45f, 80f, -80f };

        [SerializeField] private Companion companion;
        [Tooltip("Where they run when somebody scares them.")]
        [SerializeField] private Transform corner;
        [Tooltip("They notice someone who walks from further away than someone who sneaks.")]
        [SerializeField] private Vector2 noticeDistance = new Vector2(15f, 6f);
        [Tooltip("From how far away they hear a call.")]
        [SerializeField] private float callDistance = 45f;
        [Tooltip("How close they come after the first and the second call.")]
        [SerializeField] private Vector2 approach = new Vector2(9f, 4f);
        [Tooltip("Shown when they have run away, and when they are ready to take a hand.")]
        [SerializeField] private string callMessage;
        [SerializeField] private string handMessage;
        [SerializeField] private AudioSource humming;
        [SerializeField] private float hummingFade = 1.5f;
        [Tooltip("Switched on once they have met, for example a checkpoint.")]
        [SerializeField] private GameObject afterwards;
        [SerializeField] private UnityEvent onMet;

        private PlayerController player;
        private PlayerTeamwork teamwork;
        private float seenCall;
        private float calmness;
        private bool isHumming;
        private bool isHandExplained;
        private int calls;

        private void Awake()
        {
            if (CompanionBond.HasMet)
            {
                afterwards.SetActive(true);
                humming.enabled = false;
                enabled = false;
            }
        }

        private void Start()
        {
            player = companion.Player;
            teamwork = companion.Teamwork;
            seenCall = teamwork.LastCall;
            companion.Joined += Finish;
            StartCoroutine(Hide());
        }

        private void Update()
        {
            calmness = Mathf.MoveTowards(calmness, isHumming ? 1f : 0f, Time.deltaTime / hummingFade);
            humming.volume = calmness;
        }

        private IEnumerator Hide()
        {
            isHumming = true;
            while (!IsTooClose() && !HasCalled())
            {
                companion.StandFacing(companion.transform.forward, BodyPose.Sit);
                yield return null;
            }

            isHumming = false;
            companion.WillTrust = calls > 0;
            if (calls == 0)
            {
                companion.Look.Gasp();
                yield return companion.GoTo(corner.position, CornerSpeed);
                Explain(callMessage);
            }

            while (true)
            {
                yield return calls == 0 ? Cower() : ComeOut();
            }
        }

        private IEnumerator Cower()
        {
            while (!HasCalled())
            {
                // Someone who gives them time, or sneaks up quietly, may take their hand without a word.
                companion.WillTrust |= player.IsCrouching && Vector3.Distance(player.transform.position, companion.transform.position) < approach.x;
                companion.StandFacing(player.transform.position - companion.transform.position, BodyPose.Crouch);
                yield return null;
            }

            companion.WillTrust = true;
        }

        private IEnumerator ComeOut()
        {
            HasCalled();
            if (!isHandExplained)
            {
                isHandExplained = true;
                Explain(handMessage);
            }

            Vector3 way = player.transform.position - companion.transform.position;
            way.y = 0f;
            float distance = calls > 1 ? approach.y : approach.x;
            if (way.magnitude > distance + 1f)
            {
                Vector3 step = way.normalized * Mathf.Min(StepLength, way.magnitude - distance);
                foreach (float angle in WaysAround)
                {
                    Vector3 goal = companion.transform.position + Quaternion.Euler(0f, angle, 0f) * step;
                    if (Footing.CanWalk(companion.transform.position, goal))
                    {
                        yield return companion.GoTo(goal, ApproachSpeed);
                        break;
                    }
                }
            }

            companion.StandFacing(way, BodyPose.Move);
            companion.Look.LookAt(player.transform.position + Vector3.up * 3f, 0.3f);
            yield return null;
        }

        private bool IsTooClose()
        {
            float distance = Vector3.Distance(player.transform.position, companion.transform.position);
            return distance < (player.IsCrouching ? noticeDistance.y : noticeDistance.x);
        }

        private bool HasCalled()
        {
            bool isNew = teamwork.LastCall > seenCall && Vector3.Distance(player.transform.position, companion.transform.position) < callDistance;
            if (isNew)
            {
                seenCall = teamwork.LastCall;
                calls++;
                companion.Look.Answer();
            }

            return isNew;
        }

        private void Explain(string message)
        {
            player.GetComponent<Items.Inventory>().Notify(message);
        }

        private void Finish()
        {
            companion.Joined -= Finish;
            StopAllCoroutines();
            isHumming = false;
            afterwards.SetActive(true);
            onMet.Invoke();
        }
    }
}
