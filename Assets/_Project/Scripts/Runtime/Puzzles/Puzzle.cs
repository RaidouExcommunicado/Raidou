using Raidou.Core;
using UnityEngine;
using UnityEngine.Events;

namespace Raidou.Puzzles
{
    /// <summary>
    /// A lock the player opens by thinking. Every puzzle has its clue in the same room, can always be finished from any state,
    /// and after a while lights up a second clue for a player who is stuck.
    /// </summary>
    public abstract class Puzzle : MonoBehaviour
    {
        private const float HintFadeTime = 4f;

        [Header("When it is solved")]
        [SerializeField] private AudioClip solvedSound;
        [Tooltip("The red lamp, on until the puzzle is solved.")]
        [SerializeField] private GameObject lockedLamp;
        [Tooltip("The green lamp, on from then.")]
        [SerializeField] private GameObject solvedLamp;
        [SerializeField] private UnityEvent onSolved;

        [Header("Hint")]
        [Tooltip("Lights up the second clue. The clue is always there, so a flashlight finds it sooner.")]
        [SerializeField] private Light hintLight;
        [Tooltip("Seconds the player spends near the puzzle before the hint lights up.")]
        [SerializeField] private float hintAfter = 90f;
        [SerializeField] private float hintDistance = 45f;

        private Transform player;
        private float hintPower;
        private float timeNear;

        public bool IsSolved { get; private set; }
        public bool IsHintShown => timeNear >= hintAfter;

        protected Transform Player => player;

        protected virtual void Awake()
        {
            player = GameObject.FindGameObjectWithTag(GameTags.Player).transform;
            ShowLamp();
            if (hintLight != null)
            {
                hintPower = hintLight.intensity;
                hintLight.intensity = 0f;
            }
        }

        protected virtual void Update()
        {
            if (IsSolved)
            {
                return;
            }

            if (Mathf.Abs(player.position.x - transform.position.x) < hintDistance)
            {
                timeNear += Time.deltaTime;
            }

            if (IsHintShown && hintLight != null)
            {
                hintLight.intensity = Mathf.MoveTowards(hintLight.intensity, hintPower, hintPower / HintFadeTime * Time.deltaTime);
            }
        }

        protected void Solve()
        {
            IsSolved = true;
            ShowLamp();
            Sound.Play(solvedSound, transform.position);
            onSolved.Invoke();
        }

        /// <summary>Every wrong try brings the hint closer.</summary>
        protected void CountMistake(float seconds)
        {
            timeNear += seconds;
        }

        private void ShowLamp()
        {
            if (lockedLamp != null)
            {
                lockedLamp.SetActive(!IsSolved);
            }

            if (solvedLamp != null)
            {
                solvedLamp.SetActive(IsSolved);
            }
        }
    }
}
