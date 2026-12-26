using UnityEngine;

namespace Raidou.Core
{
    /// <summary>Fades a background sound in while the player is inside this box.</summary>
    [RequireComponent(typeof(BoxCollider), typeof(AudioSource))]
    public class AmbienceArea : MonoBehaviour
    {
        [Range(0f, 1f)]
        [SerializeField] private float volume = 0.45f;
        [SerializeField] private float fadeTime = 4f;

        private BoxCollider area;
        private AudioSource source;
        private Transform player;

        private void Awake()
        {
            area = GetComponent<BoxCollider>();
            source = GetComponent<AudioSource>();
            source.loop = true;
            source.spatialBlend = 0f;
            source.volume = 0f;
            player = GameObject.FindGameObjectWithTag(GameTags.Player).transform;
        }

        private void Update()
        {
            bool isInside = area.bounds.Contains(player.position);
            source.volume = Mathf.MoveTowards(source.volume, isInside ? volume : 0f, volume / fadeTime * Time.deltaTime);
            if (isInside && !source.isPlaying)
            {
                source.Play();
            }
        }
    }
}
