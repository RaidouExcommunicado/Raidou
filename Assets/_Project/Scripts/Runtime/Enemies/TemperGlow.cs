using UnityEngine;

namespace Raidou.Enemies
{
    /// <summary>Shows how angry a robot is: its eyes and lamps go from calm to furious. This is how the player sees that a trick is wearing out.</summary>
    public class TemperGlow : MonoBehaviour
    {
        private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");

        [SerializeField] private Renderer skin;
        [SerializeField] private Light[] lamps;
        [ColorUsage(false, true)]
        [SerializeField] private Color calm = new Color(2f, 1.2f, 0.35f);
        [ColorUsage(false, true)]
        [SerializeField] private Color furious = new Color(3.4f, 0.16f, 0.06f);
        [SerializeField] private float changeSpeed = 6f;

        private MaterialPropertyBlock block;
        private float shown;

        /// <summary>From 0, calm, to 1, furious.</summary>
        public float Anger { get; set; }

        private void Awake()
        {
            block = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            shown = Mathf.Lerp(shown, Anger, 1f - Mathf.Exp(-changeSpeed * Time.deltaTime));
            Color glow = Color.Lerp(calm, furious, shown);
            block.SetColor(GlowColorId, glow);
            skin.SetPropertyBlock(block);

            foreach (Light lamp in lamps)
            {
                lamp.color = glow / Mathf.Max(0.01f, glow.maxColorComponent);
            }
        }
    }
}
