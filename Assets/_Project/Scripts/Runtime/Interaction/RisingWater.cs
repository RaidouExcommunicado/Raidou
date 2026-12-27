using System.Collections;
using Raidou.Core;
using Raidou.Player;
using Raidou.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Raidou.Interaction
{
    /// <summary>
    /// Floods a shaft from below. It keeps close behind a quick player and gives a slow one a little time,
    /// but it never stops. Being under water ends the game.
    /// </summary>
    public class RisingWater : MonoBehaviour
    {
        private const float DrownTime = 1.6f;

        [Tooltip("The height at which it shows up when the pipe bursts. Out of sight is best.")]
        [SerializeField] private float lowestLevel;
        [Tooltip("The height at which it stops rising.")]
        [SerializeField] private float highestLevel;

        [Header("Speed")]
        [Tooltip("Units per second when it is close behind the player.")]
        [SerializeField] private float slowSpeed = 0.8f;
        [Tooltip("Units per second when the player is far ahead.")]
        [SerializeField] private float fastSpeed = 4.5f;
        [Tooltip("The distances below the player at which it is slow and fast.")]
        [SerializeField] private Vector2 distances = new Vector2(12f, 40f);
        [Tooltip("How far above the feet the water has to be to drown the player.")]
        [SerializeField] private float drownDepth = 3.6f;

        [Header("Sound")]
        [SerializeField] private AudioSource roar;
        [SerializeField] private AudioClip burstSound;
        [SerializeField] private AudioClip drownSound;
        [SerializeField] private float loudDistance = 12f;
        [SerializeField] private float quietDistance = 70f;

        [SerializeField] private ScreenFader fader;

        private PlayerController player;
        private float volume;
        private bool isRising;
        private bool hasDrowned;

        public float Level => transform.position.y;
        public bool IsRising => isRising;

        private void Start()
        {
            player = GameObject.FindGameObjectWithTag(GameTags.Player).GetComponent<PlayerController>();
            volume = roar.volume;
            roar.volume = 0f;
        }

        private void Update()
        {
            float below = player.transform.position.y - Level;
            float loudness = isRising ? Mathf.InverseLerp(quietDistance, loudDistance, below) : 0f;
            roar.volume = Mathf.MoveTowards(roar.volume, loudness * volume, Time.deltaTime);

            if (isRising)
            {
                float speed = Mathf.Lerp(slowSpeed, fastSpeed, Mathf.InverseLerp(distances.x, distances.y, below));
                MoveTo(Mathf.MoveTowards(Level, highestLevel, speed * Time.deltaTime));
                isRising = Level < highestLevel;
            }

            if (-below > drownDepth && !hasDrowned)
            {
                hasDrowned = true;
                StartCoroutine(Drown());
            }
        }

        /// <summary>Starts the flood.</summary>
        public void Burst()
        {
            if (!isRising && Level < highestLevel)
            {
                MoveTo(Mathf.Max(Level, lowestLevel));
                isRising = true;
                roar.Play();
                Sound.Play(burstSound, player.transform.position + Vector3.down * 12f);
            }
        }

        /// <summary>Puts the flood back in progress at this height, for example when the player starts again from a checkpoint.</summary>
        public void BurstAt(float level)
        {
            MoveTo(level);
            player = GameObject.FindGameObjectWithTag(GameTags.Player).GetComponent<PlayerController>();
            Burst();
        }

        private void MoveTo(float level)
        {
            transform.position = new Vector3(transform.position.x, level, transform.position.z);
        }

        private IEnumerator Drown()
        {
            player.enabled = false;
            Sound.Play(drownSound, player.transform.position);
            fader.FadeOut(DrownTime * 0.7f);
            yield return new WaitForSeconds(DrownTime);
            SceneManager.LoadScene(SceneNames.GameOver);
        }
    }
}
