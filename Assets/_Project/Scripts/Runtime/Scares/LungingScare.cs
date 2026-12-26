using System.Collections;
using Raidou.Enemies;
using UnityEngine;

namespace Raidou.Scares
{
    /// <summary>Something throws itself forward and stops dead, such as a creature slamming into a window or arms bursting through a wall.</summary>
    public class LungingScare : Scare
    {
        [Header("Lunge")]
        [Tooltip("What moves. Place it where it waits.")]
        [SerializeField] private Transform actor;
        [SerializeField] private Vector3 lunge = Vector3.back * 6f;
        [SerializeField] private float lungeTime = 0.08f;
        [SerializeField] private float holdTime = 1.3f;
        [SerializeField] private float retreatTime = 0.6f;
        [Tooltip("Off for something that should not be seen waiting.")]
        [SerializeField] private bool isVisibleBefore;
        [Tooltip("Appears when it hits, for example cracks and handprints.")]
        [SerializeField] private GameObject[] appearOnImpact;
        [Tooltip("Disappears when it hits, for example the unbroken wall.")]
        [SerializeField] private GameObject[] disappearOnImpact;
        [Tooltip("Optional. Its hands go up and its jaw opens.")]
        [SerializeField] private CreatureRig rig;

        private void Awake()
        {
            actor.gameObject.SetActive(isVisibleBefore);
            SetActive(appearOnImpact, false);
        }

        protected override IEnumerator Act()
        {
            Vector3 start = actor.position;
            Vector3 end = start + transform.TransformDirection(lunge);
            actor.gameObject.SetActive(true);
            if (rig != null)
            {
                rig.Raise = 1f;
                rig.JawOpen = 1f;
            }

            yield return Move(start, end, lungeTime);
            Strike();
            SetActive(appearOnImpact, true);
            SetActive(disappearOnImpact, false);

            for (float time = 0f; time < holdTime; time += Time.deltaTime)
            {
                actor.position = end + Random.insideUnitSphere * 0.12f;
                yield return null;
            }

            yield return Move(end, start, retreatTime);
            actor.gameObject.SetActive(false);
        }

        private IEnumerator Move(Vector3 from, Vector3 to, float duration)
        {
            for (float time = 0f; time < duration; time += Time.deltaTime)
            {
                actor.position = Vector3.Lerp(from, to, time / duration);
                yield return null;
            }

            actor.position = to;
        }

        private static void SetActive(GameObject[] objects, bool isActive)
        {
            foreach (GameObject item in objects)
            {
                item.SetActive(isActive);
            }
        }
    }
}
