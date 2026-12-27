using System;
using Raidou.Core;
using Raidou.Player;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>
    /// Water nobody can swim in. Whoever falls in goes under and wakes up where they last stood,
    /// unless something lives in there.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class DeepWater : MonoBehaviour
    {
        private const float SmallSplash = 0.5f;

        [SerializeField] private AudioClip splashSound;

        /// <summary>Raised when a loose object falls in.</summary>
        public event Action<Carryable> ObjectFellIn;

        /// <summary>Asks whatever lives in the water whether it takes the player who just fell in.</summary>
        public Func<bool> TryTakePlayer { get; set; }

        private void OnTriggerEnter(Collider other)
        {
            if (other.CompareTag(GameTags.Player))
            {
                Sound.Play(splashSound, other.transform.position);
                if (TryTakePlayer == null || !TryTakePlayer())
                {
                    other.GetComponent<PlayerFalling>().BlackOut();
                }
            }
            else if (other.TryGetComponent(out Carryable carryable))
            {
                Sound.Play(splashSound, other.transform.position, SmallSplash, 1.3f);
                ObjectFellIn?.Invoke(carryable);
            }
        }
    }
}
