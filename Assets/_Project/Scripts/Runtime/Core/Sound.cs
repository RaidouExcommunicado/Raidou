using UnityEngine;

namespace Raidou.Core
{
    /// <summary>Plays sound effects at a distance that suits the side-on camera, which is far from the action.</summary>
    public static class Sound
    {
        private const float FullVolumeDistance = 70f;
        private const float SilentDistance = 200f;

        public static void Play(AudioClip clip, Vector3 position, float volume = 1f, float pitch = 1f)
        {
            if (clip == null)
            {
                return;
            }

            AudioSource source = new GameObject("Sound " + clip.name).AddComponent<AudioSource>();
            source.transform.position = position;
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            SetUpDistance(source);
            source.Play();
            Object.Destroy(source.gameObject, clip.length / Mathf.Max(0.1f, pitch) + 0.1f);
        }

        public static void SetUpDistance(AudioSource source)
        {
            source.spatialBlend = 0.8f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = FullVolumeDistance;
            source.maxDistance = SilentDistance;
            source.dopplerLevel = 0f;
        }
    }
}
