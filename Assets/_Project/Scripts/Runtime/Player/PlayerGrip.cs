using Raidou.Core;
using Raidou.Items;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>
    /// How long the hands can hold on while something pulls at the player.
    /// They tire during the pull and recover slowly afterwards, so nobody can hang on forever.
    /// </summary>
    [RequireComponent(typeof(PlayerController), typeof(Inventory))]
    public class PlayerGrip : MonoBehaviour
    {
        private const float WarningLevel = 0.45f;

        [Tooltip("Seconds of steady pulling before fresh hands slip.")]
        [SerializeField] private float holdTime = 5f;
        [Tooltip("Seconds of holding won back per second without a pull.")]
        [SerializeField] private float recoverySpeed = 0.4f;
        [SerializeField] private AudioClip slip;

        private PlayerController player;
        private Inventory inventory;
        private float tiredness;
        private float lastPull = float.NegativeInfinity;
        private bool isWarned;

        /// <summary>The strength left in the hands, from 0 to 1.</summary>
        public float Left => 1f - tiredness;

        private void Awake()
        {
            player = GetComponent<PlayerController>();
            inventory = GetComponent<Inventory>();
        }

        private void Update()
        {
            if (Time.time > lastPull + Time.deltaTime * 2f)
            {
                tiredness = Mathf.MoveTowards(tiredness, 0f, recoverySpeed / holdTime * Time.deltaTime);
                isWarned &= Left < WarningLevel;
            }
        }

        /// <summary>Call every frame while something pulls at a player who is holding on.</summary>
        /// <param name="strength">1 is a normal pull. 2 tires the hands twice as fast.</param>
        public void Strain(float strength)
        {
            lastPull = Time.time;
            tiredness = Mathf.MoveTowards(tiredness, 1f, strength / holdTime * Time.deltaTime);

            if (Left < WarningLevel && !isWarned)
            {
                isWarned = true;
                inventory.Notify("Your hands are slipping!");
                Sound.Play(slip, transform.position, 0.6f);
            }

            if (tiredness >= 1f)
            {
                Sound.Play(slip, transform.position, 1f, 0.8f);
                player.LoseGrip();
            }
        }
    }
}
