using System.Collections;
using Cinemachine;
using Raidou.Core;
using Raidou.Interaction;
using Raidou.Player;
using Raidou.UI;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Scares
{
    /// <summary>The lift out of the level starts to rise, stops, and falls. The player ends up in the wrecked lift in the lower bunker.</summary>
    public class FailingLift : MonoBehaviour
    {
        [Tooltip("The middle of this lift's floor.")]
        [SerializeField] private Transform floor;
        [Tooltip("The middle of the wrecked lift's floor.")]
        [SerializeField] private Transform wreckFloor;
        [SerializeField] private SlidingDoor door;
        [SerializeField] private SlidingDoor wreckDoor;
        [SerializeField] private Light[] lamps;
        [SerializeField] private ScreenFader fader;
        [SerializeField] private CinemachineVirtualCameraBase levelCamera;

        [Header("Sound")]
        [SerializeField] private AudioClip groan;
        [SerializeField] private AudioClip powerCut;
        [SerializeField] private AudioClip fall;
        [SerializeField] private AudioClip crash;

        [Header("Timing")]
        [SerializeField] private float riseTime = 3.4f;
        [SerializeField] private float silenceTime = 1.8f;
        [SerializeField] private float fallTime = 1.7f;
        [SerializeField] private float blackTime = 2.2f;

        private bool isUsed;

        public void Play()
        {
            if (!isUsed)
            {
                isUsed = true;
                StartCoroutine(Ride());
            }
        }

        private IEnumerator Ride()
        {
            PlayerController player = GameObject.FindGameObjectWithTag(GameTags.Player).GetComponent<PlayerController>();
            door.Close();
            yield return new WaitForSeconds(1f);

            Sound.Play(groan, floor.position);
            yield return Rumble(riseTime, 0.3f);

            // The lights go out and nothing happens. Then the cable snaps.
            Sound.Play(powerCut, floor.position);
            SetLamps(false);
            yield return new WaitForSeconds(silenceTime);

            Sound.Play(fall, floor.position);
            player.Launch(Vector3.up * 13f);
            yield return Rumble(fallTime, 1f);

            fader.FadeOut(0.05f);
            yield return null;
            yield return null;

            player.Teleport(player.transform.position - floor.position + wreckFloor.position);
            player.enabled = false;
            levelCamera.PreviousStateIsValid = false; // Cut to the new place instead of flying there.
            Sound.Play(crash, wreckFloor.position);
            CameraShake.Shake(1f);
            yield return new WaitForSeconds(blackTime);

            player.enabled = true;
            fader.FadeIn(1.5f);
            yield return new WaitForSeconds(1.2f);
            wreckDoor.Open();
        }

        private static IEnumerator Rumble(float duration, float strength)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                CameraShake.Shake(strength);
                yield return null;
            }
        }

        private void SetLamps(bool isOn)
        {
            foreach (Light lamp in lamps)
            {
                lamp.enabled = isOn;
            }
        }
    }
}
