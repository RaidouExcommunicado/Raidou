using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>Light and haze from behind a closed door. It stays out until the door opens, then pours in.</summary>
    public class Daylight : MonoBehaviour
    {
        [SerializeField] private Light[] lights;
        [SerializeField] private ParticleSystem[] haze;
        [Tooltip("How much of the light gets past the closed door.")]
        [Range(0f, 1f)]
        [SerializeField] private float leak = 0.06f;
        [SerializeField] private float delay = 1.2f;
        [SerializeField] private float fadeTime = 3f;

        private float[] powers;
        private float brightness;
        private float startsAt = float.PositiveInfinity;

        private void Awake()
        {
            powers = System.Array.ConvertAll(lights, l => l.intensity);
            SetBrightness(leak);
            foreach (ParticleSystem cloud in haze)
            {
                cloud.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void Update()
        {
            if (Time.time >= startsAt && brightness < 1f)
            {
                SetBrightness(Mathf.MoveTowards(brightness, 1f, Time.deltaTime / fadeTime));
            }
        }

        /// <summary>The door in front of it starts to open.</summary>
        public void PourIn()
        {
            startsAt = Time.time + delay;
            foreach (ParticleSystem cloud in haze)
            {
                cloud.Play(true);
            }
        }

        private void SetBrightness(float value)
        {
            brightness = value;
            for (int i = 0; i < lights.Length; i++)
            {
                lights[i].intensity = powers[i] * value;
            }
        }
    }
}
