using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>A long body without legs that bends along its whole length and never holds quite still.</summary>
    [DefaultExecutionOrder(-10)] // Before the CreatureRig that sits on its upper end.
    public class BendingTrunk : MonoBehaviour
    {
        [Tooltip("From the bottom to the top.")]
        [SerializeField] private Transform[] bones;
        [Tooltip("How far each part swings to the side, in degrees.")]
        [SerializeField] private float sway = 4f;
        [SerializeField] private float swaySpeed = 1.7f;
        [Tooltip("How quickly it bends. Higher is faster.")]
        [SerializeField] private float suppleness = 5f;

        private float curl;

        /// <summary>How far the upper end leans forward, in degrees.</summary>
        public float Curl { get; set; }

        private void LateUpdate()
        {
            curl = Mathf.Lerp(curl, Curl, 1f - Mathf.Exp(-suppleness * Time.deltaTime));
            for (int i = 0; i < bones.Length; i++)
            {
                float phase = Time.time * swaySpeed - i * 0.9f;
                bones[i].localRotation = Quaternion.Euler(curl / bones.Length, 0f, Mathf.Sin(phase) * sway);
            }
        }

        /// <summary>Snaps upright and stays that way, for example to show the face to the camera.</summary>
        public void Straighten()
        {
            enabled = false;
            foreach (Transform bone in bones)
            {
                bone.localRotation = Quaternion.identity;
            }
        }
    }
}
