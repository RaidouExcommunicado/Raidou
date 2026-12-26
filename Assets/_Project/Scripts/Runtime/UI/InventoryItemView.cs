using Raidou.Items;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Raidou.UI
{
    /// <summary>The picture of one item in the open bag. Passes on what the mouse does to it.</summary>
    [RequireComponent(typeof(Image))]
    public class InventoryItemView : MonoBehaviour,
        IPointerEnterHandler, IPointerClickHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        private const float MoveSpeed = 22f;
        private const int DoubleClick = 2;

        [SerializeField] private Color restingColor = new Color(0.8f, 0.8f, 0.8f);
        [SerializeField] private Color selectedColor = Color.white;
        [SerializeField] private float selectedScale = 1.06f;
        [SerializeField] private float heldScale = 1.16f;

        private InventoryScreen screen;
        private Image picture;
        private RectTransform rect;
        private Vector2 target;
        private float targetScale = 1f;

        public InventoryItem Item { get; private set; }

        private void Awake()
        {
            picture = GetComponent<Image>();
            rect = (RectTransform)transform;
        }

        private void Update()
        {
            // The game is paused while the bag is open, so move in real time.
            float share = 1f - Mathf.Exp(-MoveSpeed * Time.unscaledDeltaTime);
            rect.anchoredPosition = Vector2.Lerp(rect.anchoredPosition, target, share);
            rect.localScale = Vector3.one * Mathf.Lerp(rect.localScale.x, targetScale, share);
        }

        public void Bind(InventoryScreen owner, InventoryItem item, Vector2 size, Vector2 position)
        {
            screen = owner;
            Item = item;
            rect.sizeDelta = size;
            rect.anchoredPosition = target = position;
        }

        public void MoveTo(Vector2 position)
        {
            target = position;
        }

        public void Show(bool isInUse, bool isSelected, bool isHeld)
        {
            picture.sprite = isInUse ? Item.Data.IconInUse : Item.Data.Icon;
            picture.color = isSelected || isHeld ? selectedColor : restingColor;
            targetScale = isHeld ? heldScale : isSelected ? selectedScale : 1f;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            screen.Select(Item);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            bool isUse = eventData.button == PointerEventData.InputButton.Right || eventData.clickCount == DoubleClick;
            if (isUse && !eventData.dragging)
            {
                screen.Use(Item);
            }
        }

        public void OnBeginDrag(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
            {
                screen.BeginDrag(Item, eventData);
            }
        }

        public void OnDrag(PointerEventData eventData)
        {
            screen.Drag(eventData);
        }

        public void OnEndDrag(PointerEventData eventData)
        {
            screen.PutDown();
        }
    }
}
