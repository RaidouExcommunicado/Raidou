using UnityEngine;

namespace Raidou.Items
{
    /// <summary>Describes a kind of item that can be carried in the bag.</summary>
    [CreateAssetMenu(menuName = "Raidou/Inventory Item Data", fileName = "InventoryItem")]
    public class InventoryItemData : ScriptableObject
    {
        [SerializeField] private string id;
        [SerializeField] private string displayName;
        [TextArea]
        [SerializeField] private string description;
        [Tooltip("Slots it takes up in the bag: width and height.")]
        [SerializeField] private Vector2Int size = Vector2Int.one;

        [Header("Pictures")]
        [Tooltip("Seen from above, with the same proportions as the slots it takes up.")]
        [SerializeField] private Sprite icon;
        [Tooltip("Shown while the item is in use. Leave empty to keep the normal picture.")]
        [SerializeField] private Sprite iconInUse;

        [Header("Use")]
        [Tooltip("Runs out, so the bag shows how much is left.")]
        [SerializeField] private bool hasCharge;
        [Tooltip("Go straight back to the game after using it.")]
        [SerializeField] private bool closesBag;
        [Tooltip("Dropping this item on that one uses it, like a battery on the flashlight.")]
        [SerializeField] private InventoryItemData usedOn;
        [Tooltip("The object that lies in the level, waiting to be picked up.")]
        [SerializeField] private GameObject prefab;

        public string Id => id;
        public string DisplayName => displayName;
        public string Description => description;
        public Vector2Int Size => size;
        public Sprite Icon => icon;
        public Sprite IconInUse => iconInUse != null ? iconInUse : icon;
        public bool HasCharge => hasCharge;
        public bool ClosesBag => closesBag;
        public InventoryItemData UsedOn => usedOn;
        public GameObject Prefab => prefab;

        private void OnValidate()
        {
            size = Vector2Int.Max(size, Vector2Int.one);
        }
    }
}
