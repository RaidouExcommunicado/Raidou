namespace Raidou.Items
{
    /// <summary>Something on the player that gives an item from the bag its purpose, such as the flashlight.</summary>
    public interface IItemUser
    {
        /// <summary>What using the item does, such as "Switch on". Null if this has nothing to do with the item.</summary>
        string DescribeUse(InventoryItem item);

        bool IsInUse(InventoryItem item);

        /// <summary>Uses the item. The message says how it went, and is null when that is plain to see.</summary>
        bool TryUse(InventoryItem item, out string message);
    }
}
