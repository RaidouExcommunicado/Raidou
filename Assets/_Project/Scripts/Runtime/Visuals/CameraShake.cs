using Cinemachine;
using UnityEngine;

namespace Raidou.Visuals
{
    /// <summary>Shakes the camera it is on. Anything can ask for a shake, for example a heavy impact.</summary>
    [AddComponentMenu("")] // Added from the virtual camera's Extensions menu.
    public class CameraShake : CinemachineExtension
    {
        private const float Frequency = 17f;

        private static float strength;
        private static bool canShake;

        [Tooltip("Largest movement in units, for a shake of strength 1.")]
        [SerializeField] private float maxOffset = 1.6f;
        [Tooltip("Largest roll in degrees, for a shake of strength 1.")]
        [SerializeField] private float maxRoll = 2.5f;
        [Tooltip("Strength lost per second.")]
        [SerializeField] private float fade = 1.3f;

        /// <summary>How hard the camera is shaking right now, from 0 to 1.</summary>
        public static float Strength => strength;

        /// <summary>Shakes the camera. 1 is a violent crash, 0.3 a heavy footstep.</summary>
        public static void Shake(float amount)
        {
            // Without a camera that shakes, nothing would ever calm it down again.
            strength = canShake ? Mathf.Clamp01(Mathf.Max(strength, amount)) : 0f;
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            strength = 0f;
            canShake = true;
        }

        protected override void OnDestroy()
        {
            strength = 0f;
            canShake = false;
            base.OnDestroy();
        }

        protected override void PostPipelineStageCallback(
            CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage, ref CameraState state, float deltaTime)
        {
            if (stage != CinemachineCore.Stage.Noise || strength <= 0f || deltaTime <= 0f)
            {
                return;
            }

            float amount = strength * strength;
            Vector3 offset = new Vector3(Wave(0f), Wave(10f), 0f) * (maxOffset * amount);
            state.PositionCorrection += state.CorrectedOrientation * offset;
            state.OrientationCorrection *= Quaternion.Euler(0f, 0f, Wave(20f) * maxRoll * amount);
            strength = Mathf.MoveTowards(strength, 0f, fade * deltaTime);
        }

        private static float Wave(float seed)
        {
            return Mathf.PerlinNoise(Time.time * Frequency, seed) * 2f - 1f;
        }
    }
}
