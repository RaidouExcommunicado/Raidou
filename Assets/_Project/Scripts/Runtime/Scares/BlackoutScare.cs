using System.Collections;
using Raidou.Core;
using Raidou.Enemies;
using UnityEngine;

namespace Raidou.Scares
{
    /// <summary>The lamps fail again and again, and something stands closer every time they come back on. After the last one it is gone.</summary>
    public class BlackoutScare : Scare
    {
        [Header("Blackouts")]
        [Tooltip("Everything that goes out: lights and glowing bulbs.")]
        [SerializeField] private GameObject[] lamps;
        [Tooltip("What comes closer.")]
        [SerializeField] private Transform actor;
        [Tooltip("Where it stands after each blackout. The last place is where it frightens the player.")]
        [SerializeField] private Transform[] places;
        [Tooltip("How long each blackout lasts, in seconds. Slow enough not to flash.")]
        [SerializeField] private float darkTime = 0.7f;
        [SerializeField] private float litTime = 1.1f;
        [SerializeField] private AudioClip powerCut;
        [Tooltip("Optional. Its hands go up at the last place.")]
        [SerializeField] private CreatureRig rig;

        protected override IEnumerator Act()
        {
            for (int i = 0; i < places.Length; i++)
            {
                yield return GoDark();
                actor.SetPositionAndRotation(places[i].position, places[i].rotation);
                actor.gameObject.SetActive(true);

                bool isLast = i == places.Length - 1;
                if (rig != null)
                {
                    rig.ResetMotion();
                    rig.Reach = isLast ? 1f : 0.3f;
                    rig.JawOpen = isLast ? 1f : 0f;
                }

                SetLamps(true);
                if (isLast)
                {
                    Strike();
                }

                yield return new WaitForSeconds(litTime);
            }

            yield return GoDark();
            actor.gameObject.SetActive(false);
            SetLamps(true);
        }

        private IEnumerator GoDark()
        {
            Sound.Play(powerCut, actor.position);
            SetLamps(false);
            yield return new WaitForSeconds(darkTime);
        }

        private void SetLamps(bool areOn)
        {
            foreach (GameObject lamp in lamps)
            {
                lamp.SetActive(areOn);
            }
        }
    }
}
