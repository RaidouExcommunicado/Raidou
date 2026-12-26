using Raidou.Core;
using Raidou.Player;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>A patch of broken glass: it crunches underfoot even when the player sneaks. Jumping over it is silent.</summary>
    [RequireComponent(typeof(Collider))]
    public class NoisyFloor : MonoBehaviour
    {
        private const float MinSpeed = 0.5f;

        [SerializeField] private float noiseRadius = 55f;
        [SerializeField] private float interval = 0.4f;
        [SerializeField] private AudioClip sound;

        private float nextNoise;

        private void OnTriggerStay(Collider other)
        {
            if (Time.time < nextNoise || !other.TryGetComponent(out PlayerController player) || !player.IsGrounded || player.Speed < MinSpeed)
            {
                return;
            }

            nextNoise = Time.time + interval;
            Sound.Play(sound, player.transform.position, 0.8f, Random.Range(0.85f, 1.15f));
            Noise.Make(player.transform.position, noiseRadius);
        }
    }
}
