using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Puzzles
{
    /// <summary>A glass tank with a tap. It holds whole units of water, and the level moves to the new amount by itself.</summary>
    public class WaterTank : MonoBehaviour
    {
        [SerializeField] private int capacity = 5;
        [SerializeField] private int amount;
        [Tooltip("The water, with its origin at the bottom and one unit high.")]
        [SerializeField] private Transform water;
        [Tooltip("How high one unit of water stands in the glass.")]
        [SerializeField] private float unitHeight = 1.3f;
        [Tooltip("Units per second.")]
        [SerializeField] private float flow = 4f;
        [SerializeField] private PullHandle tap;
        [Tooltip("On while the tap is open.")]
        [SerializeField] private GameObject openLamp;

        private float level;

        public PullHandle Tap => tap;
        public int Amount => amount;
        public int Room => capacity - amount;
        public bool IsStill => Mathf.Approximately(level, amount);

        private void Awake()
        {
            level = amount;
            SetOpen(false);
            ShowLevel();
        }

        private void Update()
        {
            if (!IsStill)
            {
                level = Mathf.MoveTowards(level, amount, flow * Time.deltaTime);
                ShowLevel();
            }
        }

        public void Add(int units)
        {
            amount = Mathf.Clamp(amount + units, 0, capacity);
        }

        public void SetOpen(bool isOpen)
        {
            tap.IsHeld = isOpen;
            openLamp.SetActive(isOpen);
        }

        private void ShowLevel()
        {
            water.gameObject.SetActive(level > 0.01f);
            Vector3 scale = water.localScale;
            scale.y = Mathf.Max(0.01f, level * unitHeight);
            water.localScale = scale;
        }
    }
}
