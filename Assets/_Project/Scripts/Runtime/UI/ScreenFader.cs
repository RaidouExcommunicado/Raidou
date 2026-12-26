using UnityEngine;
using UnityEngine.UI;

namespace Raidou.UI
{
    /// <summary>Covers the screen in black, for example while the player is moved somewhere else.</summary>
    [RequireComponent(typeof(Image))]
    public class ScreenFader : MonoBehaviour
    {
        private Image cover;
        private float target;
        private float speed;

        private void Awake()
        {
            cover = GetComponent<Image>();
            SetAlpha(0f);
        }

        private void Update()
        {
            SetAlpha(Mathf.MoveTowards(cover.color.a, target, speed * Time.deltaTime));
        }

        public void FadeOut(float time)
        {
            FadeTo(1f, time);
        }

        public void FadeIn(float time)
        {
            FadeTo(0f, time);
        }

        private void FadeTo(float alpha, float time)
        {
            target = alpha;
            speed = 1f / Mathf.Max(0.001f, time);
        }

        private void SetAlpha(float alpha)
        {
            cover.color = new Color(0f, 0f, 0f, alpha);
            cover.enabled = alpha > 0f;
        }
    }
}
