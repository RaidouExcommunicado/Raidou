using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>Swings a hanging object slowly around its top, as if in a draught.</summary>
    public class Sway : MonoBehaviour
    {
        [Tooltip("Largest swing, in degrees.")]
        [SerializeField] private float angle = 3f;
        [Tooltip("Seconds for one full swing.")]
        [SerializeField] private float period = 5f;

        private Quaternion restRotation;
        private float phase;

        private void Awake()
        {
            restRotation = transform.localRotation;
            phase = Random.value * Mathf.PI * 2f;
        }

        private void Update()
        {
            float time = Time.time * Mathf.PI * 2f / period + phase;
            transform.localRotation = restRotation * Quaternion.Euler(Mathf.Sin(time * 0.73f) * angle * 0.5f, 0f, Mathf.Sin(time) * angle);
        }
    }
}
