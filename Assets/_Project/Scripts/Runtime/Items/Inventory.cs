using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Raidou.Items
{
    /// <summary>
    /// The bag on the player's back. Its contents are kept at checkpoints and when going to the next level.
    /// </summary>
    public class Inventory : MonoBehaviour
    {
        private static List<InventoryItem> savedItems;
        private static HashSet<string> savedPickups;

        [Tooltip("Number of slots: width and height.")]
        [SerializeField] private Vector2Int size = new Vector2Int(8, 2);
        [Tooltip("What is in the bag at the start of a new game.")]
        [SerializeField] private InventoryItemData[] startingItems;

        private HashSet<string> takenPickups = new HashSet<string>();
        private IItemUser[] users;

        /// <summary>Raised with a short text for the player, for example after picking something up.</summary>
        public event Action<string> Noticed;

        public InventoryGrid Grid { get; private set; }
        /// <summary>True when the bag was not loaded from a checkpoint or an earlier level.</summary>
        public bool IsNewGame { get; private set; }

        /// <summary>Forgets the saved bag, for a new game.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ClearSaved()
        {
            savedItems = null;
            savedPickups = null;
        }

        private void Awake()
        {
            users = GetComponents<IItemUser>();
            Grid = new InventoryGrid(size);
            IsNewGame = savedItems == null;

            if (IsNewGame)
            {
                foreach (InventoryItemData item in startingItems)
                {
                    Grid.TryAdd(new InventoryItem(item));
                }

                return;
            }

            savedItems.ForEach(item => Grid.Restore(item.Copy()));
            takenPickups = new HashSet<string>(savedPickups);
        }

        /// <summary>Keeps the bag as it is now, to come back to after a retry or in the next level.</summary>
        public void Save()
        {
            savedItems = Grid.Items.Select(item => item.Copy()).ToList();
            savedPickups = new HashSet<string>(takenPickups);
        }

        public bool HasTaken(string pickupId)
        {
            return takenPickups.Contains(pickupId);
        }

        /// <summary>Puts something from the level into the bag. Returns false if there is no room.</summary>
        public bool TryPickUp(InventoryItemData item, string pickupId)
        {
            if (!Grid.TryAdd(new InventoryItem(item)))
            {
                Notify("The bag is full");
                return false;
            }

            takenPickups.Add(pickupId);
            Notify($"{item.DisplayName} put in the bag");
            return true;
        }

        public string DescribeUse(InventoryItem item)
        {
            return users.Select(user => user.DescribeUse(item)).FirstOrDefault(use => use != null);
        }

        public bool IsInUse(InventoryItem item)
        {
            return users.Any(user => user.IsInUse(item));
        }

        public bool TryUse(InventoryItem item)
        {
            IItemUser user = users.FirstOrDefault(candidate => candidate.DescribeUse(item) != null);
            if (user == null)
            {
                return false;
            }

            bool isUsed = user.TryUse(item, out string message);
            if (message != null)
            {
                Notify(message);
            }

            return isUsed;
        }

        public void Notify(string message)
        {
            Noticed?.Invoke(message);
        }
    }
}
