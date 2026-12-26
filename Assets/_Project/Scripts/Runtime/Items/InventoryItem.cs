using UnityEngine;

namespace Raidou.Items
{
    /// <summary>One item in the bag: what it is, where it lies and how much is left in it.</summary>
    public class InventoryItem
    {
        public InventoryItem(InventoryItemData data, float charge = 1f)
        {
            Data = data;
            Charge = charge;
        }

        public InventoryItemData Data { get; }
        /// <summary>The top left slot it covers. X counts from the left and Y from the top.</summary>
        public Vector2Int Cell { get; set; }
        /// <summary>How much is left, from 0 to 1.</summary>
        public float Charge { get; set; }
        public RectInt Area => new RectInt(Cell, Data.Size);

        public InventoryItem Copy()
        {
            return new InventoryItem(Data, Charge) { Cell = Cell };
        }
    }
}
