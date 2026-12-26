using System.Collections.Generic;
using System.Linq;
using Raidou.Core;
using Raidou.Items;
using Raidou.Player;
using Raidou.Scares;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Raidou.UI
{
    /// <summary>
    /// The open bag. The game pauses while the player looks inside, arranges things and uses them.
    /// The slots are never drawn: the player only sees the bag and what is in it.
    /// </summary>
    [RequireComponent(typeof(InventoryInput), typeof(AudioSource))]
    public class InventoryScreen : MonoBehaviour
    {
        private const float MessageTime = 2.5f;

        [SerializeField] private GameObject panel;
        [Tooltip("Covers exactly the slots on the bottom of the bag.")]
        [SerializeField] private RectTransform slots;
        [SerializeField] private InventoryItemView itemTemplate;
        [Tooltip("The shadow under a lifted item, where it will land.")]
        [SerializeField] private Image landingShadow;
        [SerializeField] private Notice notice;

        [Header("Text")]
        [SerializeField] private Text nameText;
        [SerializeField] private Text detailText;
        [SerializeField] private Text hintText;

        [Header("Sounds")]
        [SerializeField] private AudioClip openSound;
        [SerializeField] private AudioClip closeSound;
        [SerializeField] private AudioClip liftSound;
        [SerializeField] private AudioClip placeSound;
        [SerializeField] private AudioClip useSound;
        [SerializeField] private AudioClip refuseSound;

        private readonly Dictionary<InventoryItem, InventoryItemView> views = new Dictionary<InventoryItem, InventoryItemView>();

        private InventoryInput input;
        private AudioSource audioSource;
        private Inventory inventory;
        private PlayerInput playerInput;
        private PlayerController player;
        private PlayerClimbing climbing;
        private PlayerHands hands;

        private InventoryItem selected;
        private InventoryItem held;
        private Vector2Int landingCell;
        private Vector2 dragOffset;
        private bool isDragging;
        private string message;
        private float messageUntil;

        public bool IsOpen { get; private set; }

        private float SlotSize => slots.rect.width / inventory.Grid.Size.x;
        /// <summary>The item that the held one would be used on if it were put down now.</summary>
        private InventoryItem UseTarget
        {
            get
            {
                InventoryItem under = held != null ? inventory.Grid.ItemAt(landingCell) : null;
                return under != null && held.Data.UsedOn == under.Data ? under : null;
            }
        }

        private void Awake()
        {
            input = GetComponent<InventoryInput>();
            audioSource = GetComponent<AudioSource>();
            audioSource.ignoreListenerPause = true;
            panel.SetActive(false);

            GameObject playerObject = GameObject.FindGameObjectWithTag(GameTags.Player);
            inventory = playerObject.GetComponent<Inventory>();
            playerInput = playerObject.GetComponent<PlayerInput>();
            player = playerObject.GetComponent<PlayerController>();
            climbing = playerObject.GetComponent<PlayerClimbing>();
            hands = playerObject.GetComponent<PlayerHands>();
        }

        private void OnEnable()
        {
            inventory.Noticed += ShowMessage;
        }

        private void OnDisable()
        {
            inventory.Noticed -= ShowMessage;
            if (IsOpen)
            {
                SetPaused(false); // Never leave the game frozen, for example when the level is unloaded.
            }
        }

        private void Start()
        {
            if (inventory.IsNewGame)
            {
                notice.Show("Tab or Y: open the bag");
            }
        }

        private void Update()
        {
            if (!IsOpen)
            {
                if (input.OpenPressed)
                {
                    TryOpen();
                }

                return;
            }

            if (input.OpenPressed || input.ClosePressed)
            {
                Close();
                return;
            }

            if (!isDragging)
            {
                UpdateButtons();
            }

            if (IsOpen)
            {
                Refresh();
            }
        }

        public bool TryOpen()
        {
            if (IsOpen || !player.enabled || JumpscareCamera.IsPlayerCaught)
            {
                return false;
            }

            if (climbing.IsActive || hands.IsHolding)
            {
                notice.Show("Both hands are busy");
                return false;
            }

            IsOpen = true;
            SetPaused(true);
            panel.SetActive(true);
            notice.Hide();
            message = null;
            selected = inventory.Grid.Items.Count > 0 ? inventory.Grid.Items[0] : null;
            Play(openSound);
            Refresh();
            return true;
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            held = null;
            isDragging = false;
            IsOpen = false;
            SetPaused(false);
            panel.SetActive(false);
            Play(closeSound);
        }

        public void Select(InventoryItem item)
        {
            if (held == null)
            {
                selected = item;
            }
        }

        public void Use(InventoryItem item)
        {
            if (held != null)
            {
                return;
            }

            if (!inventory.TryUse(item))
            {
                Play(refuseSound);
                return;
            }

            if (item.Data.ClosesBag)
            {
                Close();
            }
            else
            {
                Play(useSound);
            }
        }

        public void BeginDrag(InventoryItem item, PointerEventData pointer)
        {
            if (held == null)
            {
                Lift(item);
                isDragging = true;
                dragOffset = CenterOf(item.Cell, item.Data.Size) - ToSlots(pointer.pressPosition, pointer.pressEventCamera);
                Drag(pointer);
            }
        }

        public void Drag(PointerEventData pointer)
        {
            if (!isDragging)
            {
                return;
            }

            Vector2 position = ToSlots(pointer.position, pointer.pressEventCamera);
            views[held].MoveTo(position + dragOffset);

            // A battery held over the flashlight counts, even when it is a little off.
            Vector2 corner = position + dragOffset - Vector2.Scale(held.Data.Size, new Vector2(SlotSize, -SlotSize)) * 0.5f;
            Vector2Int cell = new Vector2Int(Mathf.RoundToInt(corner.x / SlotSize), Mathf.RoundToInt(-corner.y / SlotSize));
            landingCell = inventory.Grid.ClampInside(cell, held.Data.Size);
        }

        /// <summary>Puts the held item down where its shadow is, or uses it on what lies there.</summary>
        public void PutDown()
        {
            if (held == null)
            {
                return;
            }

            InventoryItem item = held;
            bool isUse = UseTarget != null;
            held = null;
            isDragging = false;

            if (isUse)
            {
                Use(item);
            }
            else
            {
                Play(inventory.Grid.TryMove(item, landingCell) ? placeSound : refuseSound);
            }
        }

        private void UpdateButtons()
        {
            if (input.Step != Vector2Int.zero)
            {
                TakeStep(input.Step);
            }

            if (input.MovePressed && held != null)
            {
                PutDown();
            }
            else if (input.MovePressed && selected != null)
            {
                Lift(selected);
            }
            else if (input.UsePressed && selected != null)
            {
                Use(selected);
            }
        }

        private void TakeStep(Vector2Int step)
        {
            if (held != null)
            {
                landingCell = inventory.Grid.ClampInside(landingCell + step, held.Data.Size);
                views[held].MoveTo(CenterOf(landingCell, held.Data.Size));
            }
            else
            {
                selected = FindNeighbour(step) ?? selected;
            }
        }

        /// <summary>The nearest item in a direction, preferring the ones straight ahead.</summary>
        private InventoryItem FindNeighbour(Vector2Int step)
        {
            InventoryItem best = null;
            float bestCost = float.MaxValue;
            foreach (InventoryItem item in inventory.Grid.Items)
            {
                Vector2 offset = item.Area.center - (selected != null ? selected.Area.center : Vector2.zero);
                float ahead = Vector2.Dot(offset, step);
                float cost = ahead + (offset - (Vector2)step * ahead).magnitude * 2f;
                if (item != selected && ahead > 0f && cost < bestCost)
                {
                    best = item;
                    bestCost = cost;
                }
            }

            return best;
        }

        private void Lift(InventoryItem item)
        {
            selected = held = item;
            landingCell = item.Cell;
            Play(liftSound);
        }

        private void Refresh()
        {
            RemoveOldViews();
            InventoryItem useTarget = UseTarget;

            foreach (InventoryItem item in inventory.Grid.Items)
            {
                if (!views.TryGetValue(item, out InventoryItemView view))
                {
                    view = Instantiate(itemTemplate, slots);
                    view.Bind(this, item, (Vector2)item.Data.Size * SlotSize, CenterOf(item.Cell, item.Data.Size));
                    views.Add(item, view);
                }

                view.Show(inventory.IsInUse(item), item == selected || item == useTarget, item == held);
                if (item != held)
                {
                    view.MoveTo(CenterOf(item.Cell, item.Data.Size));
                }
            }

            ShowLandingShadow(useTarget == null);
            ShowText(useTarget != null);
        }

        private void RemoveOldViews()
        {
            foreach (InventoryItem item in views.Keys.Except(inventory.Grid.Items).ToList())
            {
                Destroy(views[item].gameObject);
                views.Remove(item);
                selected = selected == item ? null : selected;
            }
        }

        private void ShowLandingShadow(bool isLanding)
        {
            landingShadow.enabled = held != null && isLanding;
            if (landingShadow.enabled)
            {
                landingShadow.sprite = held.Data.Icon;
                landingShadow.rectTransform.sizeDelta = (Vector2)held.Data.Size * SlotSize;
                landingShadow.rectTransform.anchoredPosition = CenterOf(landingCell, held.Data.Size);
                views[held].transform.SetAsLastSibling();
            }
        }

        private void ShowText(bool isUsingHeld)
        {
            bool hasMessage = message != null && Time.unscaledTime < messageUntil;
            nameText.text = selected == null ? string.Empty
                : selected.Data.HasCharge ? $"{selected.Data.DisplayName}   {Mathf.CeilToInt(selected.Charge * 100f)}%"
                : selected.Data.DisplayName;
            detailText.text = hasMessage ? message : selected != null ? selected.Data.Description : "The bag is empty";

            string use = selected != null ? inventory.DescribeUse(selected) : null;
            string move = held != null ? "Put down" : "Move";
            if (isUsingHeld)
            {
                hintText.text = input.IsUsingController ? $"A: {use}" : $"Let go: {use}";
            }
            else if (input.IsUsingController)
            {
                hintText.text = $"A: {move}     {(use != null && held == null ? $"X: {use}     " : string.Empty)}B: Close";
            }
            else
            {
                hintText.text = $"Drag: Move     {(use != null && held == null ? $"Right click: {use}     " : string.Empty)}Tab: Close";
            }
        }

        private void ShowMessage(string text)
        {
            if (IsOpen)
            {
                message = text;
                messageUntil = Time.unscaledTime + MessageTime;
            }
            else
            {
                notice.Show(text);
            }
        }

        private void SetPaused(bool isPaused)
        {
            Time.timeScale = isPaused ? 0f : 1f;
            AudioListener.pause = isPaused;
            playerInput.IsPaused = isPaused;
        }

        private void Play(AudioClip clip)
        {
            if (clip != null && audioSource.isActiveAndEnabled)
            {
                audioSource.PlayOneShot(clip);
            }
        }

        /// <summary>The middle of an item, measured from the top left corner of the slots.</summary>
        private Vector2 CenterOf(Vector2Int cell, Vector2Int size)
        {
            return new Vector2(cell.x + size.x * 0.5f, -(cell.y + size.y * 0.5f)) * SlotSize;
        }

        private Vector2 ToSlots(Vector2 screenPosition, Camera eventCamera)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(slots, screenPosition, eventCamera, out Vector2 local);
            return local - new Vector2(slots.rect.xMin, slots.rect.yMax);
        }
    }
}
