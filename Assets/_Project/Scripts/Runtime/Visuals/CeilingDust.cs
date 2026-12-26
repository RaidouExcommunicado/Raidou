using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>Lets a little dust trickle from the ceiling now and then, and at once when something heavy shakes the room.</summary>
    public class CeilingDust : MonoBehaviour
    {
        [SerializeField] private ParticleSystem[] dust;
        [Tooltip("Shortest and longest wait between two trickles, in seconds.")]
        [SerializeField] private Vector2 pause = new Vector2(6f, 18f);
        [Tooltip("Shortest and longest trickle, in seconds.")]
        [SerializeField] private Vector2 length = new Vector2(1.2f, 3.5f);
        [Tooltip("How hard the camera has to shake to bring dust down.")]
        [Range(0f, 1f)]
        [SerializeField] private float shakeNeeded = 0.3f;

        private float timeLeft;

        public bool IsFalling { get; private set; }

        private void Start()
        {
            timeLeft = Random.Range(0f, pause.y);
        }

        private void Update()
        {
            timeLeft -= Time.deltaTime;
            if (!IsFalling && (timeLeft <= 0f || CameraShake.Strength >= shakeNeeded))
            {
                Fall(true);
            }
            else if (IsFalling && timeLeft <= 0f)
            {
                Fall(false);
            }
        }

        private void Fall(bool fall)
        {
            IsFalling = fall;
            Vector2 time = fall ? length : pause;
            timeLeft = Random.Range(time.x, time.y);
            foreach (ParticleSystem part in dust)
            {
                if (fall)
                {
                    part.Play(false);
                }
                else
                {
                    part.Stop(false, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }
    }
}
