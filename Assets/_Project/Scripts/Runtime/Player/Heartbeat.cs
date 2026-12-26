using Raidou.Enemies;
using UnityEngine;

namespace Raidou.Player
{
    /// <summary>The player's heartbeat gets louder and faster as a creature comes closer.</summary>
    [RequireComponent(typeof(AudioSource))]
    public class Heartbeat : MonoBehaviour
    {
        [Tooltip("How close a creature has to be before the heartbeat starts.")]
        [SerializeField] private float audibleDistance = 60f;
        [Range(0f, 1f)]
        [SerializeField] private float loudest = 0.9f;
        [SerializeField] private float fastest = 1.7f;

        private AudioSource source;
        private float fear;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
        }

        private void Update()
        {
            fear = Mathf.MoveTowards(fear, Creature.MeasureThreat(transform.position, audibleDistance), Time.deltaTime * 1.2f);
            source.volume = loudest * fear;
            source.pitch = Mathf.Lerp(1f, fastest, fear);

            if (source.isPlaying != fear > 0f)
            {
                if (fear > 0f)
                {
                    source.Play();
                }
                else
                {
                    source.Stop();
                }
            }
        }
    }
}
