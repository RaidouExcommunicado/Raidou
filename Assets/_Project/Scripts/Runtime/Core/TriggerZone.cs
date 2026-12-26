using UnityEngine;
using UnityEngine.Events;

namespace Raidou.Core
{
    /// <summary>Runs an event the first time the player walks into this trigger.</summary>
    [RequireComponent(typeof(Collider))]
    public class TriggerZone : MonoBehaviour
    {
        [SerializeField] private UnityEvent onEntered;

        private bool isUsed;

        private void OnTriggerEnter(Collider other)
        {
            if (!isUsed && other.CompareTag(GameTags.Player))
            {
                isUsed = true;
                onEntered.Invoke();
            }
        }
    }
}
