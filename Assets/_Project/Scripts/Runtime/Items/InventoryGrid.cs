using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Raidou.Items
{
    /// <summary>The slots of the bag. Items cover a rectangle of slots and never overlap.</summary>
    public class InventoryGrid
    {
        private readonly List<InventoryItem> items = new List<InventoryItem>();

        public InventoryGrid(Vector2Int size)
        {
            Size = size;
        }

        public Vector2Int Size { get; }
        public IReadOnlyList<InventoryItem> Items => items;

        public InventoryItem Find(InventoryItemData data)
        {
            return items.Find(item => item.Data == data);
        }

        public InventoryItem ItemAt(Vector2Int cell)
        {
            return items.Find(item => item.Area.Contains(cell));
        }

        /// <summary>Puts an item in the first place where it fits. Returns false if there is none.</summary>
        public bool TryAdd(InventoryItem item)
        {
            if (!TryFindSpace(item.Data.Size, items, out Vector2Int cell))
            {
                return false;
            }

            item.Cell = cell;
            items.Add(item);
            return true;
        }

        /// <summary>Puts an item back exactly where it was, for example when loading.</summary>
        public void Restore(InventoryItem item)
        {
            items.Add(item);
        }

        public void Remove(InventoryItem item)
        {
            items.Remove(item);
        }

        /// <summary>The nearest slot to this one where an item of this size stays inside the bag.</summary>
        public Vector2Int ClampInside(Vector2Int cell, Vector2Int itemSize)
        {
            return Vector2Int.Max(Vector2Int.zero, Vector2Int.Min(cell, Size - itemSize));
        }

        /// <summary>
        /// Moves an item. Whatever lies there makes room, going to the space the item left behind if it can.
        /// Returns false, and changes nothing, if the bag is too full for that.
        /// </summary>
        public bool TryMove(InventoryItem item, Vector2Int cell)
        {
            RectInt target = new RectInt(cell, item.Data.Size);
            if (!IsInside(target))
            {
                return false;
            }

            List<InventoryItem> inTheWay = items.FindAll(other => other != item && other.Area.Overlaps(target));
            List<InventoryItem> settled = items.Except(inTheWay).ToList();
            Dictionary<InventoryItem, Vector2Int> before = items.ToDictionary(other => other, other => other.Cell);
            Vector2Int swap = item.Cell - cell;
            item.Cell = cell;

            foreach (InventoryItem other in inTheWay)
            {
                RectInt swapped = new RectInt(other.Cell + swap, other.Data.Size);
                if (IsFree(swapped, settled))
                {
                    other.Cell = swapped.position;
                }
                else if (TryFindSpace(other.Data.Size, settled, out Vector2Int space))
                {
                    other.Cell = space;
                }
                else
                {
                    foreach (KeyValuePair<InventoryItem, Vector2Int> old in before)
                    {
                        old.Key.Cell = old.Value;
                    }

                    return false;
                }

                settled.Add(other);
            }

            return true;
        }

        private bool TryFindSpace(Vector2Int itemSize, List<InventoryItem> others, out Vector2Int cell)
        {
            for (int x = 0; x <= Size.x - itemSize.x; x++)
            {
                for (int y = 0; y <= Size.y - itemSize.y; y++)
                {
                    cell = new Vector2Int(x, y);
                    if (IsFree(new RectInt(cell, itemSize), others))
                    {
                        return true;
                    }
                }
            }

            cell = default;
            return false;
        }

        private bool IsFree(RectInt area, List<InventoryItem> others)
        {
            return IsInside(area) && !others.Exists(other => other.Area.Overlaps(area));
        }

        private bool IsInside(RectInt area)
        {
            return area.xMin >= 0 && area.yMin >= 0 && area.xMax <= Size.x && area.yMax <= Size.y;
        }
    }
}
