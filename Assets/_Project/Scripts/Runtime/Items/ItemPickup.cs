using Raidou.Core;
using Raidou.Interaction;
using UnityEngine;

namespace Raidou.Items
{
    /// <summary>An item lying in the level. Grabbing it puts it in the bag. Needs a trigger collider to be grabbed by.</summary>
    [RequireComponent(typeof(Collider))]
    public class ItemPickup : MonoBehaviour, IPullable
    {
        [SerializeField] private InventoryItemData item;
        [SerializeField] private AudioClip sound;

        private Inventory inventory;
        private string id;

        private void Start()
        {
            inventory = GameObject.FindGameObjectWithTag(GameTags.Player).GetComponent<Inventory>();

            // No two pickups lie in the same place, so that tells them apart after a retry.
            id = $"{gameObject.scene.name} {transform.position}";
            if (inventory.HasTaken(id))
            {
                gameObject.SetActive(false);
            }
        }

        public void Pull()
        {
            if (inventory.TryPickUp(item, id))
            {
                Sound.Play(sound, transform.position);
                gameObject.SetActive(false);
            }
        }
    }
}
