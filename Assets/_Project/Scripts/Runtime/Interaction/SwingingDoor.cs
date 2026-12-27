using System.Collections;
using Raidou.Core;
using Raidou.Visuals;
using UnityEngine;

namespace Raidou.Interaction
{
    /// <summary>A heavy door that swings around its own origin, the hinge. It lets the player through only once it is out of the way.</summary>
    public class SwingingDoor : MonoBehaviour
    {
        [Tooltip("Degrees it turns to open.")]
        [SerializeField] private float openAngle = 100f;
        [Tooltip("Seconds the bolts take before it starts to move.")]
        [SerializeField] private float boltTime = 1.2f;
        [SerializeField] private float openTime = 4f;
        [Tooltip("Blocks the way until the door is this far open.")]
        [SerializeField] private Collider blocker;
        [Range(0f, 1f)]
        [SerializeField] private float passableAt = 0.6f;

        [Header("Feel")]
        [SerializeField] private AudioClip boltSound;
        [SerializeField] private AudioClip openSound;
        [SerializeField] private float shake = 0.3f;

        private bool isOpening;

        public bool IsOpen { get; private set; }

        public void Open()
        {
            if (!isOpening)
            {
                isOpening = true;
                StartCoroutine(Swing());
            }
        }

        private IEnumerator Swing()
        {
            Sound.Play(boltSound, transform.position);
            CameraShake.Shake(shake);
            yield return new WaitForSeconds(boltTime);

            Sound.Play(openSound, transform.position);
            Quaternion closed = transform.localRotation;
            for (float time = 0f; time < openTime; time += Time.deltaTime)
            {
                float openness = Mathf.SmoothStep(0f, 1f, time / openTime);
                transform.localRotation = closed * Quaternion.Euler(0f, openAngle * openness, 0f);
                blocker.enabled = openness < passableAt;
                yield return null;
            }

            transform.localRotation = closed * Quaternion.Euler(0f, openAngle, 0f);
            blocker.enabled = false;
            IsOpen = true;
        }
    }
}
