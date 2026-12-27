using System.Collections;
using Raidou.Core;
using Raidou.Interaction;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Scares
{
    /// <summary>A body that drops out of the dark on a rope and jerks to a stop. Place it where it should end up hanging.</summary>
    public class FallingBody : Scare
    {
        [Header("Fall")]
        [SerializeField] private float dropHeight = 34f;
        [SerializeField] private AudioClip ropeSound;
        [Tooltip("When the rope gives way in the rope sound, in seconds.")]
        [SerializeField] private float creakTime = 0.47f;
        [SerializeField] private float fallTime = 0.3f;
        [SerializeField] private float swingAngle = 24f;
        [SerializeField] private float swingPeriod = 2.3f;
        [SerializeField] private float swingTime = 7f;
        [Tooltip("How hard the body starts to swing if the player can hold on to it, in units per second.")]
        [SerializeField] private float ropeShove = 9f;
        [Tooltip("Takes over once the big swings have died down.")]
        [SerializeField] private Sway sway;
        [Tooltip("Optional. Lets the player swing from the body once it hangs there. It has to be disabled until then.")]
        [SerializeField] private SwingRope rope;

        private Vector3 hangingPosition;
        private Quaternion restRotation;
        private Renderer[] parts;

        private void Awake()
        {
            hangingPosition = transform.position;
            restRotation = transform.localRotation;
            parts = GetComponentsInChildren<Renderer>();
            sway.enabled = false;
            SetVisible(false);
        }

        protected override IEnumerator Act()
        {
            Sound.Play(ropeSound, hangingPosition);
            yield return new WaitForSeconds(creakTime);

            SetVisible(true);
            for (float time = 0f; time < fallTime; time += Time.deltaTime)
            {
                float fallen = time / fallTime;
                transform.position = hangingPosition + Vector3.up * (dropHeight * (1f - fallen * fallen));
                yield return null;
            }

            transform.position = hangingPosition;
            Strike();
            if (rope != null)
            {
                rope.enabled = true;
                rope.Shove(rope.Axis * ropeShove);
                yield break;
            }

            for (float time = 0f; time < swingTime; time += Time.deltaTime)
            {
                float strength = Mathf.Exp(-time * 0.55f) * (1f - time / swingTime);
                float angle = Mathf.Sin(time * Mathf.PI * 2f / swingPeriod) * swingAngle * strength;
                transform.localRotation = restRotation * Quaternion.Euler(angle * 0.4f, time * 25f * strength, angle);
                yield return null;
            }

            sway.enabled = true;
        }

        private void SetVisible(bool isVisible)
        {
            foreach (Renderer part in parts)
            {
                part.enabled = isVisible;
            }
        }
    }
}
