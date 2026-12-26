using UnityEngine;
using UnityEngine.UI;

namespace Raidou.UI
{
    /// <summary>A line of text that shows up during the game and fades away again.</summary>
    [RequireComponent(typeof(Text))]
    public class Notice : MonoBehaviour
    {
        [SerializeField] private float showTime = 3f;
        [SerializeField] private float fadeTime = 0.6f;

        private Text text;
        private float timeLeft;

        private void Awake()
        {
            text = GetComponent<Text>();
            SetAlpha(0f);
        }

        private void Update()
        {
            timeLeft = Mathf.Max(0f, timeLeft - Time.deltaTime);
            SetAlpha(Mathf.Clamp01(timeLeft / fadeTime));
        }

        public void Show(string message)
        {
            text.text = message;
            timeLeft = showTime;
        }

        public void Hide()
        {
            timeLeft = 0f;
            SetAlpha(0f);
        }

        private void SetAlpha(float alpha)
        {
            Color color = text.color;
            color.a = alpha;
            text.color = color;
            text.enabled = alpha > 0f;
        }
    }
}
