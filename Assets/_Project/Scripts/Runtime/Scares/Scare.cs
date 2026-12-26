using System.Collections;
using Raidou.Core;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Scares
{
    /// <summary>A scripted fright that plays once. Start it from a <see cref="TriggerZone"/>.</summary>
    public abstract class Scare : MonoBehaviour
    {
        [Header("Scare")]
        [SerializeField] private AudioClip sting;
        [Range(0f, 1f)]
        [SerializeField] private float volume = 1f;
        [Range(0f, 1f)]
        [SerializeField] private float shake = 0.6f;
        [Tooltip("Seconds between setting it off and the scare.")]
        [SerializeField] private float delay;

        private bool hasPlayed;

        public void Play()
        {
            if (!hasPlayed)
            {
                hasPlayed = true;
                StartCoroutine(PlayAfterDelay());
            }
        }

        protected abstract IEnumerator Act();

        /// <summary>The loud part. Call it at the exact moment the scare lands.</summary>
        protected void Strike()
        {
            Sound.Play(sting, Camera.main.transform.position, volume);
            CameraShake.Shake(shake);
        }

        private IEnumerator PlayAfterDelay()
        {
            yield return new WaitForSeconds(delay);
            yield return Act();
        }
    }
}
