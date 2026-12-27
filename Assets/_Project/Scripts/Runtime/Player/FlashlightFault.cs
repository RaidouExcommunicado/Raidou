using Raidou.Core;
using Raidou.Enemies;
using Raidou.Items;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// The old flashlight has a loose contact: now and then it wavers, goes dark for a moment and comes back by itself.
    /// <see cref="Flashlight"/> runs it and dims the light to match.
    /// </summary>
    [RequireComponent(typeof(Inventory), typeof(PlayerSnare))]
    public class FlashlightFault : MonoBehaviour
    {
        private const float WaverSpeed = 6f;
        private const float ReturnTime = 0.25f;

        [Tooltip("The light may cut out each time it has shone for this many seconds.")]
        [SerializeField] private float interval = 8f;
        [Tooltip("How likely it is to cut out each time. 0 is never.")]
        [Range(0f, 1f)]
        [SerializeField] private float chance = 0.25f;
        [Tooltip("How long it stays dark, in seconds.")]
        [SerializeField] private float darkTime = 3f;
        [Tooltip("How long it wavers first, as a warning, in seconds.")]
        [SerializeField] private float warningTime = 0.8f;
        [Tooltip("It does not cut out while it holds back an enemy this close. That would leave no time to run.")]
        [SerializeField] private float mercyDistance = 25f;
        [SerializeField] private AudioClip failSound;
        [SerializeField] private AudioClip returnSound;

        private Inventory inventory;
        private PlayerSnare snare;
        private EnemyAI[] enemies;
        private float shineTime;
        private float warningLeft;
        private float darkLeft;
        private bool hasExplained;

        public bool IsDark => darkLeft > 0f;
        /// <summary>How much of its normal brightness the light has: 1, or less while the contact is loose.</summary>
        public float Brightness { get; private set; } = 1f;

        private void Awake()
        {
            inventory = GetComponent<Inventory>();
            snare = GetComponent<PlayerSnare>();
        }

        private void Start()
        {
            enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
        }

        /// <summary>Runs the fault for this frame.</summary>
        public void Tick(bool isShining)
        {
            if (IsDark)
            {
                WaitForReturn();
            }
            else if (warningLeft > 0f)
            {
                Waver(isShining);
            }
            else
            {
                Brightness = Mathf.MoveTowards(Brightness, 1f, Time.deltaTime / ReturnTime);
                Shine(isShining);
            }
        }

        private void Shine(bool isShining)
        {
            shineTime += isShining ? Time.deltaTime : 0f;
            if (shineTime < interval)
            {
                return;
            }

            shineTime = 0f;
            if (Random.value < chance && !WouldBeUnfair())
            {
                warningLeft = warningTime;
            }
        }

        /// <summary>The light sinks in slow waves. It never flashes, to stay easy on sensitive players.</summary>
        private void Waver(bool isShining)
        {
            warningLeft -= Time.deltaTime;
            float progress = 1f - Mathf.Clamp01(warningLeft / warningTime);
            Brightness = Mathf.Lerp(1f, 0.15f, progress) * Mathf.Lerp(0.7f, 1f, Mathf.PerlinNoise(Time.time * WaverSpeed, 7f));

            if (warningLeft <= 0f && isShining && !WouldBeUnfair())
            {
                darkLeft = darkTime;
                Brightness = 0f;
                Sound.Play(failSound, transform.position);
                Explain();
            }
        }

        private void WaitForReturn()
        {
            darkLeft -= Time.deltaTime;
            if (!IsDark)
            {
                Sound.Play(returnSound, transform.position, 0.7f, 0.85f);
            }
        }

        private void Explain()
        {
            if (!hasExplained)
            {
                hasExplained = true;
                inventory.Notify("The flashlight has a loose contact. Give it a moment");
            }
        }

        private bool WouldBeUnfair()
        {
            return snare.IsCaught || HoldsBackEnemyNearby();
        }

        private bool HoldsBackEnemyNearby()
        {
            foreach (EnemyAI enemy in enemies)
            {
                if (enemy != null && enemy.IsFrozen && Vector3.Distance(enemy.transform.position, transform.position) < mercyDistance)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
