using Raidou.Core;
using UnityEngine;

namespace Raidou.Items
{
    /// <summary>Tells the player about the controls the first time they come here.</summary>
    [RequireComponent(typeof(Collider))]
    public class HintZone : MonoBehaviour
    {
        [SerializeField] private string message;

        private bool isUsed;

        private void OnTriggerEnter(Collider other)
        {
            if (!isUsed && other.CompareTag(GameTags.Player))
            {
                isUsed = true;
                other.GetComponent<Inventory>().Notify(message);
            }
        }
    }
}
